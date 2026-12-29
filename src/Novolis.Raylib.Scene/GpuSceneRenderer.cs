using System.Numerics;
using System.Runtime.InteropServices;
using Novolis.Raylib.Rendering;
using Novolis.Raylib.Windowing;

namespace Novolis.Raylib.Scene;

/// <summary>
/// One Raylib context and persistent triangle batches for a camera sequence.
/// Rebuild after geometry, textures, or lighting change.
/// </summary>
public sealed unsafe class GpuSceneRenderer : IDisposable
{
    const int ShadowSize = 1024;

    readonly Gl gl;
    readonly int scale;
    readonly int width, height;
    readonly uint geometry, composite, framebuffer, resolve, readback, readbackColor, array, buffer;
    readonly uint opaqueFrame, opaqueColor;
    readonly uint[] targets = new uint[6];
    readonly List<(uint texture, uint bump, uint normal, int first, uint count, bool glass)> batches = [];
    readonly bool hasGlass;
    readonly SceneLight[] lights;
    readonly Dictionary<string, uint> textures = new(StringComparer.OrdinalIgnoreCase);
    Vector3 boundsMin = new(float.MaxValue);
    Vector3 boundsMax = new(float.MinValue);
    float[] shadowLens = [];
    uint shadows, irradiance;
    uint nv12Luma, nv12Chroma;
    readonly uint[] nv12Frame = new uint[2];
    readonly uint[] nv12Color = new uint[2];
    int nv12Slot;
    readonly uint[] videoPack = new uint[2];
    int videoInFlight, videoOldest;
    bool videoReady, disposed;

    /// <summary>Upload geometry and bake lighting once. Dimensions are output pixels.</summary>
    public GpuSceneRenderer(SceneDocument scene, string textureFolder, int width, int height, int scale = 1)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrWhiteSpace(textureFolder);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (scale is not (1 or 2))
            throw new ArgumentOutOfRangeException(nameof(scale));
        scene.Validate();
        this.scale = scale;
        this.width = width;
        this.height = height;
        lights = scene.Lights.Where(light => light.Watts > 0).ToArray();

        Window.SetConfigFlags(WindowStateFlags.Hidden);
        Window.Init(64, 64, "Novolis.Raylib.Scene");
        try
        {
            if (!Window.IsReady())
                throw new InvalidOperationException("Raylib context failed");
            gl = new Gl();
            gl.Disable(Gl.CullFace);
            gl.Disable(Gl.Blend);
            gl.Viewport(0, 0, width, height);
            geometry = gl.Compile(SceneShaders.Vertex, SceneShaders.Material);
            composite = gl.Compile(SceneShaders.Screen, SceneShaders.Composite);
            gl.UseProgram(composite);
            gl.Uniform1i(gl.Uniform(composite, "regions"), scene.Volumes.Count);
            for (int i = 0; i < scene.Volumes.Count; i++)
            {
                var zone = scene.Volumes[i];
                gl.Uniform3(composite, $"mid[{i}]", zone.Center);
                gl.Uniform3(composite, $"spanBox[{i}]", zone.Half);
                gl.Uniform3(composite, $"bounce[{i}]", zone.Irradiance);
            }

            readback = gl.GenFramebuffer();
            gl.BindFramebuffer(Gl.Framebuffer, readback);
            readbackColor = gl.GenTexture();
            gl.BindTexture(Gl.Texture2D, readbackColor);
            gl.TexImage2D(Gl.Texture2D, 0, (int)Gl.Rgba8, width, height, 0, Gl.Rgba, Gl.UnsignedByte, null);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.Nearest);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMagFilter, (int)Gl.Nearest);
            gl.FramebufferTexture2D(Gl.Framebuffer, Gl.ColorAttachment0, Gl.Texture2D, readbackColor, 0);
            if (gl.CheckFramebufferStatus(Gl.Framebuffer) != Gl.FramebufferComplete)
                throw new InvalidOperationException("Incomplete capture framebuffer");

            int drawWidth = width * scale;
            int drawHeight = height * scale;
            resolve = gl.GenFramebuffer();
            gl.BindFramebuffer(Gl.Framebuffer, resolve);
            var resolved = gl.GenRenderbuffer();
            gl.BindRenderbuffer(Gl.Renderbuffer, resolved);
            gl.RenderbufferStorage(Gl.Renderbuffer, Gl.Rgba8, drawWidth, drawHeight);
            gl.FramebufferRenderbuffer(Gl.Framebuffer, Gl.ColorAttachment0, Gl.Renderbuffer, resolved);

            opaqueFrame = gl.GenFramebuffer();
            gl.BindFramebuffer(Gl.Framebuffer, opaqueFrame);
            opaqueColor = gl.GenTexture();
            gl.BindTexture(Gl.Texture2D, opaqueColor);
            gl.TexImage2D(Gl.Texture2D, 0, (int)Gl.Rgba8, drawWidth, drawHeight, 0, Gl.Rgba, Gl.UnsignedByte, null);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.Linear);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMagFilter, (int)Gl.Linear);
            gl.FramebufferTexture2D(Gl.Framebuffer, Gl.ColorAttachment0, Gl.Texture2D, opaqueColor, 0);
            if (gl.CheckFramebufferStatus(Gl.Framebuffer) != Gl.FramebufferComplete)
                throw new InvalidOperationException("Incomplete opaque capture framebuffer");

            framebuffer = gl.GenFramebuffer();
            gl.BindFramebuffer(Gl.Framebuffer, framebuffer);
            var draws = stackalloc uint[6];
            for (int i = 0; i < 6; i++)
            {
                targets[i] = gl.GenTexture();
                gl.BindTexture(Gl.Texture2D, targets[i]);
                gl.TexImage2D(Gl.Texture2D, 0, (int)Gl.Rgba16f, drawWidth, drawHeight, 0, Gl.Rgba, Gl.Float, null);
                gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.Nearest);
                gl.TexParameteri(Gl.Texture2D, Gl.TextureMagFilter, (int)Gl.Nearest);
                gl.FramebufferTexture2D(Gl.Framebuffer, Gl.ColorAttachment0 + (uint)i, Gl.Texture2D, targets[i], 0);
                draws[i] = Gl.ColorAttachment0 + (uint)i;
            }

            gl.DrawBuffers(6, draws);
            uint depth = gl.GenRenderbuffer();
            gl.BindRenderbuffer(Gl.Renderbuffer, depth);
            gl.RenderbufferStorage(Gl.Renderbuffer, Gl.DepthComponent24, drawWidth, drawHeight);
            gl.FramebufferRenderbuffer(Gl.Framebuffer, Gl.DepthAttachment, Gl.Renderbuffer, depth);
            if (gl.CheckFramebufferStatus(Gl.Framebuffer) != Gl.FramebufferComplete)
                throw new InvalidOperationException("Incomplete framebuffer");

            array = gl.GenVertexArray();
            gl.BindVertexArray(array);
            buffer = gl.GenBuffer();
            gl.BindBuffer(Gl.ArrayBuffer, buffer);
            Upload(scene, textureFolder);
            hasGlass = batches.Exists(batch => batch.glass);
            Bake();
            gl.Check();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Output width in pixels.</summary>
    public int Width => width;

    /// <summary>Output height in pixels.</summary>
    public int Height => height;

    /// <summary>Supersampling factor used while drawing, 1 or 2.</summary>
    public int Scale => scale;

    /// <summary>Bytes in one top-down NV12 video frame.</summary>
    public int Nv12FrameBytes => checked(width * height * 3 / 2);

    /// <summary>Packed top-down NV12 texture after <see cref="DrawNv12"/>.</summary>
    public uint Nv12Texture
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            EnsureVideo();
            return nv12Color[nv12Slot ^ 1];
        }
    }

    /// <summary>Packed NV12 texture from the draw before <see cref="Nv12Texture"/>.</summary>
    public uint Nv12PreviousTexture
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            EnsureVideo();
            return nv12Color[nv12Slot];
        }
    }

    /// <summary>Capture one complete frame in bottom-up RGBA order.</summary>
    public void Draw(SceneCamera view, Span<byte> pixels, bool enhanced = true)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(view);
        if (pixels.Length != checked(width * height * 4))
            throw new ArgumentException("Expected RGBA buffer", nameof(pixels));

        RenderFrame(view, enhanced);
        gl.BindBuffer(Gl.PixelPackBuffer, 0);
        gl.BindFramebuffer(Gl.ReadFramebuffer, readback);
        fixed (byte* p = pixels)
            gl.ReadPixels(0, 0, width, height, Gl.Rgba, Gl.UnsignedByte, p);
        gl.Check();
    }

    /// <summary>Render one frame into the packed NV12 texture and wait for the GPU.</summary>
    public void DrawNv12(SceneCamera view, bool enhanced = true)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(view);
        if ((width & 1) != 0 || (height & 1) != 0)
            throw new InvalidOperationException("NV12 capture needs even width and height.");
        if (videoInFlight != 0)
            throw new InvalidOperationException("Finish NV12 readback before drawing a GPU encode frame.");

        EnsureVideo();
        RenderFrame(view, enhanced);
        ConvertNv12(nv12Slot);
        gl.Flush();
        nv12Slot ^= 1;
    }

    /// <summary>Render one frame and start GPU NV12 readback. At most two frames may be in flight.</summary>
    public void QueueNv12(SceneCamera view, bool enhanced = true)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(view);
        if ((width & 1) != 0 || (height & 1) != 0)
            throw new InvalidOperationException("NV12 capture needs even width and height.");
        if (videoInFlight == 2)
            throw new InvalidOperationException("Read the oldest NV12 frame before queueing another.");

        EnsureVideo();
        RenderFrame(view, enhanced);
        ConvertNv12(0);
        int slot = (videoOldest + videoInFlight) & 1;
        gl.PixelStorei(Gl.PackAlignment, 1);
        gl.BindBuffer(Gl.PixelPackBuffer, videoPack[slot]);
        gl.BindFramebuffer(Gl.ReadFramebuffer, nv12Frame[0]);
        gl.ReadPixels(0, 0, width, height + height / 2, Gl.Red, Gl.UnsignedByte, null);
        gl.BindBuffer(Gl.PixelPackBuffer, 0);
        gl.PixelStorei(Gl.PackAlignment, 4);
        videoInFlight++;
    }

    /// <summary>Copy the oldest queued NV12 frame. Blocks until that readback finishes.</summary>
    public void ReadNv12(Span<byte> nv12)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (nv12.Length != Nv12FrameBytes)
            throw new ArgumentException("Expected NV12 buffer", nameof(nv12));
        if (videoInFlight == 0)
            throw new InvalidOperationException("No NV12 frame is queued.");

        gl.BindBuffer(Gl.PixelPackBuffer, videoPack[videoOldest]);
        void* mapped = gl.MapBuffer(Gl.PixelPackBuffer, Gl.ReadOnly);
        if (mapped == null)
            throw new InvalidOperationException("NV12 readback map failed");
        try
        {
            new ReadOnlySpan<byte>(mapped, nv12.Length).CopyTo(nv12);
        }
        finally
        {
            gl.UnmapBuffer(Gl.PixelPackBuffer);
            gl.BindBuffer(Gl.PixelPackBuffer, 0);
        }

        videoOldest ^= 1;
        videoInFlight--;
    }

    void RenderFrame(SceneCamera view, bool enhanced)
    {
        var forward = Vector3.Normalize(view.Target - view.Eye);
        var right = Vector3.Normalize(Vector3.Cross(view.Up, forward));
        if (!float.IsFinite(right.X) || view.LensMm <= 0)
            throw new ArgumentException("Invalid view", nameof(view));

        int drawWidth = width * scale;
        int drawHeight = height * scale;
        gl.BindFramebuffer(Gl.Framebuffer, framebuffer);
        gl.Enable(Gl.DepthTest);
        gl.Viewport(0, 0, drawWidth, drawHeight);
        gl.ClearColor(0, 0, 0, 0);
        gl.Clear(Gl.ColorBufferBit | Gl.DepthBufferBit);
        gl.UseProgram(geometry);
        gl.Uniform3(geometry, "eye", view.Eye);
        gl.Uniform3(geometry, "forwardDir", forward);
        gl.Uniform3(geometry, "rightDir", right);
        gl.Uniform2f(gl.Uniform(geometry, "lens"), view.LensMm / 18f, view.LensMm * width / (18f * height));
        DrawBatches(glass: false);
        Composite(view, enhanced, glassPass: false, forward, right);

        if (hasGlass)
        {
            gl.BindFramebuffer(Gl.ReadFramebuffer, resolve);
            gl.BindFramebuffer(Gl.DrawFramebuffer, opaqueFrame);
            gl.BlitFramebuffer(0, 0, drawWidth, drawHeight, 0, 0, drawWidth, drawHeight, Gl.ColorBufferBit, Gl.Nearest);

            gl.BindFramebuffer(Gl.Framebuffer, framebuffer);
            gl.Enable(Gl.DepthTest);
            gl.Viewport(0, 0, drawWidth, drawHeight);
            gl.Clear(Gl.ColorBufferBit);
            gl.UseProgram(geometry);
            gl.Uniform3(geometry, "eye", view.Eye);
            gl.Uniform3(geometry, "forwardDir", forward);
            gl.Uniform3(geometry, "rightDir", right);
            gl.Uniform2f(gl.Uniform(geometry, "lens"), view.LensMm / 18f, view.LensMm * width / (18f * height));
            DrawBatches(glass: true);
            Composite(view, enhanced, glassPass: true, forward, right);
        }

        gl.BindFramebuffer(Gl.DrawFramebuffer, readback);
        gl.BlitFramebuffer(0, 0, drawWidth, drawHeight, 0, 0, width, height, Gl.ColorBufferBit, Gl.Linear);
    }

    void DrawBatches(bool glass)
    {
        gl.ActiveTexture(Gl.Texture0);
        foreach (var (texture, bump, normal, first, count, isGlass) in batches)
        {
            if (isGlass != glass)
                continue;
            gl.ActiveTexture(Gl.Texture0);
            gl.BindTexture(Gl.Texture2D, texture);
            gl.Uniform1i(gl.Uniform(geometry, "paint"), 0);
            gl.Uniform1f(gl.Uniform(geometry, "hasAlbedo"), texture == 0 ? 0 : 1);
            gl.ActiveTexture(Gl.Texture0 + 1);
            gl.BindTexture(Gl.Texture2D, bump);
            gl.Uniform1i(gl.Uniform(geometry, "bump"), 1);
            gl.Uniform1f(gl.Uniform(geometry, "hasBump"), bump == 0 ? 0 : 1);
            gl.ActiveTexture(Gl.Texture0 + 2);
            gl.BindTexture(Gl.Texture2D, normal);
            gl.Uniform1i(gl.Uniform(geometry, "normalMap"), 2);
            gl.Uniform1f(gl.Uniform(geometry, "hasNormal"), normal == 0 ? 0 : 1);
            gl.ActiveTexture(Gl.Texture0);
            gl.DrawArrays(Gl.Triangles, first, (int)count);
        }
    }

    void Composite(SceneCamera view, bool enhanced, bool glassPass, Vector3 forward, Vector3 right)
    {
        int drawWidth = width * scale;
        int drawHeight = height * scale;
        gl.BindFramebuffer(Gl.Framebuffer, resolve);
        gl.Disable(Gl.DepthTest);
        gl.Viewport(0, 0, drawWidth, drawHeight);
        gl.UseProgram(composite);
        for (int i = 0; i < 6; i++)
        {
            uint unit = i < 3 ? (uint)i : i == 5 ? 8u : (uint)(i + 2);
            gl.ActiveTexture(Gl.Texture0 + unit);
            gl.BindTexture(Gl.Texture2D, targets[i]);
            gl.Uniform1i(gl.Uniform(composite, "layer" + i), (int)unit);
        }

        gl.ActiveTexture(Gl.Texture0 + 7);
        gl.BindTexture(Gl.Texture2D, opaqueColor);
        gl.Uniform1i(gl.Uniform(composite, "opaqueColor"), 7);
        gl.Uniform1i(gl.Uniform(composite, "glassPass"), glassPass ? 1 : 0);
        gl.Uniform1i(gl.Uniform(composite, "enhanced"), enhanced ? 1 : 0);
        gl.ActiveTexture(Gl.Texture0 + 4);
        gl.BindTexture(Gl.Texture3D, irradiance);
        gl.ActiveTexture(Gl.Texture0 + 3);
        gl.BindTexture(Gl.Texture2DArray, shadows);
        gl.Uniform1i(gl.Uniform(composite, "depths"), 3);
        gl.Uniform3(composite, "forwardDir", forward);
        gl.Uniform3(composite, "rightDir", right);
        gl.Uniform2f(gl.Uniform(composite, "lens"), view.LensMm / 18f, view.LensMm * width / (18f * height));
        gl.Uniform3(composite, "eye", view.Eye);

        float Rank(int i)
        {
            var delta = lights[i].Eye - view.Eye;
            float ahead = Math.Clamp(Vector3.Dot(delta, forward), 0, 22);
            return ((delta - ahead * forward).LengthSquared() + ahead * ahead * .06f + 1) / MathF.Sqrt(lights[i].Watts);
        }

        var sorted = lights.Length == 0 ? [] : Enumerable.Range(0, lights.Length).OrderBy(Rank).Take(49).ToArray();
        float cutoff = sorted.Length == 49 ? Rank(sorted[48]) : float.PositiveInfinity;
        int lamp = 0;
        foreach (int id in sorted.Take(48))
        {
            var light = lights[id];
            var axis = Vector3.Normalize(light.Target - light.Eye);
            gl.Uniform1f(gl.Uniform(composite, $"layerId[{lamp}]"), id);
            gl.Uniform3(composite, $"side[{lamp}]", Side(axis));
            float weight = Math.Clamp(4 * (1 - Rank(id) / cutoff), 0, 1);
            var color = light.Tint * light.Watts * weight;
            gl.Uniform3(composite, $"lamp[{lamp}]", light.Eye - view.Eye);
            gl.Uniform3(composite, $"tint[{lamp}]", color);
            gl.Uniform3(composite, $"axis[{lamp}]", axis);
            gl.Uniform1f(gl.Uniform(composite, $"shadowLens[{lamp}]"), shadowLens[id]);
            lamp++;
        }

        gl.Uniform1i(gl.Uniform(composite, "count"), lamp);
        gl.DrawArrays(Gl.Triangles, 0, 3);
        gl.BindFramebuffer(Gl.DrawFramebuffer, readback);
        gl.BlitFramebuffer(0, 0, drawWidth, drawHeight, 0, 0, width, height, Gl.ColorBufferBit, Gl.Linear);
    }

    void EnsureVideo()
    {
        if (videoReady)
            return;

        nv12Luma = gl.Compile(SceneShaders.Screen, SceneShaders.Nv12Luma);
        nv12Chroma = gl.Compile(SceneShaders.Screen, SceneShaders.Nv12Chroma);
        for (int i = 0; i < nv12Color.Length; i++)
            nv12Color[i] = CreatePlane(Gl.R8, width, height + height / 2, out nv12Frame[i]);
        int bytes = Nv12FrameBytes;
        for (int i = 0; i < videoPack.Length; i++)
        {
            videoPack[i] = gl.GenBuffer();
            gl.BindBuffer(Gl.PixelPackBuffer, videoPack[i]);
            gl.BufferData(Gl.PixelPackBuffer, bytes, null, Gl.StreamRead);
        }

        gl.BindBuffer(Gl.PixelPackBuffer, 0);
        videoReady = true;
        gl.Check();
    }

    uint CreatePlane(uint format, int planeWidth, int planeHeight, out uint frame)
    {
        uint texture = gl.GenTexture();
        gl.BindTexture(Gl.Texture2D, texture);
        uint layout = format == Gl.R8 ? Gl.Red : Gl.Rg;
        gl.TexImage2D(Gl.Texture2D, 0, (int)format, planeWidth, planeHeight, 0, layout, Gl.UnsignedByte, null);
        gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.Nearest);
        gl.TexParameteri(Gl.Texture2D, Gl.TextureMagFilter, (int)Gl.Nearest);
        frame = gl.GenFramebuffer();
        gl.BindFramebuffer(Gl.Framebuffer, frame);
        gl.FramebufferTexture2D(Gl.Framebuffer, Gl.ColorAttachment0, Gl.Texture2D, texture, 0);
        if (gl.CheckFramebufferStatus(Gl.Framebuffer) != Gl.FramebufferComplete)
            throw new InvalidOperationException("Incomplete NV12 framebuffer");
        return texture;
    }

    void ConvertNv12(int slot)
    {
        gl.Disable(Gl.DepthTest);
        gl.ActiveTexture(Gl.Texture0);
        gl.BindTexture(Gl.Texture2D, readbackColor);
        gl.BindFramebuffer(Gl.Framebuffer, nv12Frame[slot]);
        gl.UseProgram(nv12Luma);
        gl.Uniform1i(gl.Uniform(nv12Luma, "frame"), 0);
        gl.Uniform1i(gl.Uniform(nv12Luma, "frameHeight"), height);
        gl.Viewport(0, 0, width, height);
        gl.DrawArrays(Gl.Triangles, 0, 3);

        gl.UseProgram(nv12Chroma);
        gl.Uniform1i(gl.Uniform(nv12Chroma, "frame"), 0);
        gl.Uniform1i(gl.Uniform(nv12Chroma, "frameHeight"), height);
        gl.Viewport(0, height, width, height / 2);
        gl.DrawArrays(Gl.Triangles, 0, 3);
    }

    /// <summary>Closing the owned context releases all of its GPU objects.</summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        gl?.Dispose();
        if (Window.IsReady())
            Window.Close();
    }

    void Upload(SceneDocument scene, string folder)
    {
        var verts = new List<Vertex>();
        foreach (var group in scene.Parts.GroupBy(part => (Maps: MapKey(part, folder), Glass: IsGlass(part.Material))))
        {
            int first = verts.Count;
            uint texture = 0;
            uint bump = 0;
            uint normal = 0;
            if (group.Key.Maps.Albedo is { } key)
                texture = LoadTexture(key.path, key.mipmaps);
            if (group.Key.Maps.Bump is { } bumpKey)
                bump = LoadTexture(bumpKey.path, bumpKey.mipmaps);
            if (group.Key.Maps.Normal is { } normalKey)
                normal = LoadTexture(normalKey.path, normalKey.mipmaps);
            foreach (var part in group)
            {
                var material = part.Material;
                float surface = texture == 0 && bump == 0 && normal == 0 ? 0 : material.Surface switch
                {
                    SurfaceKind.Decal => 2,
                    SurfaceKind.AntiGlareDisplay => 3,
                    _ => 1,
                };
                var finish = new Vector4(material.Metallic, material.Roughness, material.Emission, surface);
                var lobe = new Vector4(material.Coat, material.Sheen, material.Transmission, material.Alpha);
                var film = new Vector4(material.Ior, material.Anisotropy, material.GrainMm, material.ReliefMm);
                var glow = material.EmissionColor;
                bool cornerUv = material.Uv is { } uv && uv.Length == part.Indices.Length;
                var smooth = part.Normals is { } authored && authored.Length == part.Vertices.Length
                    ? authored
                    : null;
                for (int i = 0; i < part.Indices.Length; i += 3)
                {
                    Vector3 a = part.Vertices[part.Indices[i]];
                    Vector3 b = part.Vertices[part.Indices[i + 1]];
                    Vector3 c = part.Vertices[part.Indices[i + 2]];
                    boundsMin = Vector3.Min(boundsMin, Vector3.Min(a, Vector3.Min(b, c)));
                    boundsMax = Vector3.Max(boundsMax, Vector3.Max(a, Vector3.Max(b, c)));
                    var cross = Vector3.Cross(b - a, c - a);
                    if (cross.LengthSquared() < 1e-18f)
                        continue;
                    var face = Vector3.Normalize(cross);
                    for (int j = 0; j < 3; j++)
                    {
                        int k = part.Indices[i + j];
                        Vector2 coord = default;
                        if (material.Uv is { } coords)
                        {
                            coord = cornerUv ? coords[i + j] : coords[k];
                            if (material.UvSpace == UvSpace.Bottom)
                                coord.Y = 1 - coord.Y;
                        }

                        var n = face;
                        if (smooth is not null && smooth[k].LengthSquared() > 1e-12f)
                            n = Vector3.Normalize(smooth[k]);
                        verts.Add(new Vertex(part.Vertices[k], n, part.Color, coord, finish, lobe, film, material.Absorption, glow));
                    }
                }
            }

            batches.Add((texture, bump, normal, first, (uint)(verts.Count - first), group.Key.Glass));
        }

        var span = CollectionsMarshal.AsSpan(verts);
        fixed (Vertex* data = span)
            gl.BufferData(Gl.ArrayBuffer, span.Length * sizeof(Vertex), data, Gl.StaticDraw);

        uint index = 0;
        int offset = 0;
        foreach (int size in new[] { 3, 3, 3, 2, 4, 4, 4, 1, 3 })
        {
            gl.EnableVertexAttribArray(index);
            gl.VertexAttribPointer(index++, size, Gl.Float, 0, sizeof(Vertex), (void*)offset);
            offset += size * sizeof(float);
        }
    }

    void Bake()
    {
        int limit;
        gl.GetInteger(Gl.MaxArrayTextureLayers, &limit);
        if (lights.Length > limit)
            throw new InvalidOperationException("Shadow array capacity exceeded");

        shadows = gl.GenTexture();
        gl.BindTexture(Gl.Texture2DArray, shadows);
        int layers = Math.Max(1, lights.Length);
        gl.TexImage3D(Gl.Texture2DArray, 0, (int)Gl.DepthComponent24, ShadowSize, ShadowSize, layers, 0, Gl.DepthComponent, Gl.Float, null);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureMinFilter, (int)Gl.Linear);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureMagFilter, (int)Gl.Linear);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureWrapS, (int)Gl.ClampToEdge);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureWrapT, (int)Gl.ClampToEdge);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureCompareMode, (int)Gl.CompareRefToTexture);
        gl.TexParameteri(Gl.Texture2DArray, Gl.TextureCompareFunc, (int)Gl.Lequal);

        var pass = gl.GenFramebuffer();
        gl.BindFramebuffer(Gl.Framebuffer, pass);
        gl.DrawBuffer(Gl.None);
        gl.ReadBuffer(Gl.None);
        gl.Viewport(0, 0, ShadowSize, ShadowSize);
        gl.Enable(Gl.DepthTest);
        gl.Enable(Gl.PolygonOffsetFill);
        gl.PolygonOffset(1.15f, 1.6f);
        var shader = gl.Compile(SceneShaders.Vertex, SceneShaders.ShadowFragment);
        gl.UseProgram(shader);
        var grid = new RadianceGrid(lights.Select(light => light.Eye));
        float[] distances = new float[ShadowSize * ShadowSize];
        uint triangles = (uint)batches.Sum(batch => (int)batch.count);
        shadowLens = new float[System.Math.Max(1, lights.Length)];
        for (int i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            var axis = Vector3.Normalize(light.Target - light.Eye);
            var right = Side(axis);
            float lens = FitShadowLens(light.Eye, axis, right);
            shadowLens[i] = lens;
            gl.FramebufferTextureLayer(Gl.Framebuffer, Gl.DepthAttachment, shadows, 0, i);
            gl.Clear(Gl.DepthBufferBit);
            gl.Uniform2f(gl.Uniform(shader, "lens"), lens, lens);
            gl.Uniform3(shader, "eye", light.Eye);
            gl.Uniform3(shader, "forwardDir", axis);
            gl.Uniform3(shader, "rightDir", right);
            gl.DrawArrays(Gl.Triangles, 0, (int)triangles);
            fixed (float* values = distances)
                gl.ReadPixels(0, 0, ShadowSize, ShadowSize, Gl.DepthComponent, Gl.Float, values);
            grid.Scatter(light.Eye, axis, right, light.Tint * light.Watts, distances, ShadowSize, lens);
        }

        irradiance = grid.Upload(gl, composite);
        gl.Disable(Gl.PolygonOffsetFill);
        gl.DeleteFramebuffer(pass);
        gl.DeleteProgram(shader);
        gl.Viewport(0, 0, width * scale, height * scale);
        gl.Finish();
    }

    uint LoadTexture(string path, bool mipmaps)
    {
        if (textures.TryGetValue(path + mipmaps, out var cached))
            return cached;
        var loaded = Textures.Load(path);
        if (!loaded.IsValid)
            throw new InvalidDataException(path);
        gl.BindTexture(Gl.Texture2D, loaded.Id);
        if (mipmaps)
        {
            gl.GenerateMipmap(Gl.Texture2D);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.LinearMipmapLinear);
        }
        else
        {
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMinFilter, (int)Gl.Linear);
            gl.TexParameteri(Gl.Texture2D, Gl.TextureMagFilter, (int)Gl.Linear);
        }

        textures[path + mipmaps] = loaded.Id;
        return loaded.Id;
    }

    static bool IsGlass(SceneMaterial material) =>
        material.Transmission > 0.18f || material.Alpha < 0.82f;

    static (string path, bool mipmaps)? TextureKey(string? texture, string folder, bool mipmaps)
    {
        if (string.IsNullOrWhiteSpace(texture))
            return null;
        var path = Path.IsPathRooted(texture)
            ? texture
            : Path.Combine(folder, texture);
        return (path, mipmaps);
    }

    static ((string path, bool mipmaps)? Albedo, (string path, bool mipmaps)? Bump, (string path, bool mipmaps)? Normal) MapKey(
        ScenePart part,
        string folder) =>
        (
            TextureKey(part.Material.Texture, folder, part.Material.Mipmaps),
            TextureKey(part.Material.BumpTexture, folder, part.Material.Mipmaps),
            TextureKey(part.Material.NormalTexture, folder, part.Material.Mipmaps));

    float FitShadowLens(Vector3 eye, Vector3 axis, Vector3 right)
    {
        if (boundsMin.X > boundsMax.X)
            return .23f;

        var up = Vector3.Cross(axis, right);
        float maxSlope = 0;
        bool any = false;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                (i & 1) == 0 ? boundsMin.X : boundsMax.X,
                (i & 2) == 0 ? boundsMin.Y : boundsMax.Y,
                (i & 4) == 0 ? boundsMin.Z : boundsMax.Z);
            var p = corner - eye;
            float z = Vector3.Dot(p, axis);
            if (z < .05f)
                continue;
            any = true;
            maxSlope = System.MathF.Max(maxSlope, System.MathF.Abs(Vector3.Dot(p, right)) / z);
            maxSlope = System.MathF.Max(maxSlope, System.MathF.Abs(Vector3.Dot(p, up)) / z);
        }

        if (!any || maxSlope < 1e-4f)
            return .23f;
        return System.Math.Clamp(.90f / maxSlope, .08f, 6f);
    }

    static Vector3 Side(Vector3 axis) =>
        Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) > .96f ? Vector3.UnitZ : Vector3.UnitY, axis));

    [StructLayout(LayoutKind.Sequential)]
    readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector3 Color, Vector2 Uv, Vector4 Surface, Vector4 Lobe, Vector4 Film, float Absorb, Vector3 Glow);
}
