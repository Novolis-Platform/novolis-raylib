using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Novolis.Raylib.Scene;

/// <summary>Minimal OpenGL 3.3 entry points loaded from the Raylib context. No Silk.NET.</summary>
internal sealed unsafe class Gl : IDisposable
{
    internal const uint DepthTest = 0x0B71;
    internal const uint CullFace = 0x0B44;
    internal const uint Blend = 0x0BE2;
    internal const uint Texture2D = 0x0DE1;
    internal const uint Texture2DArray = 0x8C1A;
    internal const uint Texture3D = 0x806F;
    internal const uint Texture0 = 0x84C0;
    internal const uint Framebuffer = 0x8D40;
    internal const uint DrawFramebuffer = 0x8CA9;
    internal const uint ReadFramebuffer = 0x8CA8;
    internal const uint Renderbuffer = 0x8D41;
    internal const uint ColorAttachment0 = 0x8CE0;
    internal const uint DepthAttachment = 0x8D00;
    internal const uint FramebufferComplete = 0x8CD5;
    internal const uint Rgba8 = 0x8058;
    internal const uint R8 = 0x8229;
    internal const uint Rg8 = 0x822B;
    internal const uint Rgba16f = 0x881A;
    internal const uint Rgb16f = 0x881B;
    internal const uint DepthComponent24 = 0x81A6;
    internal const uint Rgba = 0x1908;
    internal const uint Rgb = 0x1907;
    internal const uint Red = 0x1903;
    internal const uint Rg = 0x8227;
    internal const uint DepthComponent = 0x1902;
    internal const uint UnsignedByte = 0x1401;
    internal const uint Float = 0x1406;
    internal const uint PackAlignment = 0x0D05;
    internal const uint ArrayBuffer = 0x8892;
    internal const uint PixelPackBuffer = 0x88EB;
    internal const uint StaticDraw = 0x88E4;
    internal const uint StreamRead = 0x88E1;
    internal const uint ReadOnly = 0x88B8;
    internal const uint Triangles = 0x0004;
    internal const uint ColorBufferBit = 0x00004000;
    internal const uint DepthBufferBit = 0x00000100;
    internal const uint TextureMinFilter = 0x2801;
    internal const uint TextureMagFilter = 0x2800;
    internal const uint TextureCompareMode = 0x884C;
    internal const uint TextureCompareFunc = 0x884D;
    internal const uint CompareRefToTexture = 0x884E;
    internal const uint TextureWrapS = 0x2802;
    internal const uint TextureWrapT = 0x2803;
    internal const uint ClampToEdge = 0x812F;
    internal const uint Lequal = 0x0203;
    internal const uint PolygonOffsetFill = 0x8037;
    internal const uint Linear = 0x2601;
    internal const uint Nearest = 0x2600;
    internal const uint LinearMipmapLinear = 0x2703;
    internal const uint MaxArrayTextureLayers = 0x88FF;
    internal const uint VertexShader = 0x8B31;
    internal const uint FragmentShader = 0x8B30;
    internal const uint CompileStatus = 0x8B81;
    internal const uint LinkStatus = 0x8B82;
    internal const uint None = 0;

    readonly nint library;
    readonly delegate* unmanaged<byte*, nint> getProc;
    bool disposed;

    internal Gl()
    {
        if (OperatingSystem.IsWindows())
        {
            library = NativeLibrary.Load("opengl32.dll");
            getProc = (delegate* unmanaged<byte*, nint>)NativeLibrary.GetExport(library, "wglGetProcAddress");
        }
        else if (OperatingSystem.IsLinux())
        {
            library = NativeLibrary.Load("libGL.so.1");
            getProc = (delegate* unmanaged<byte*, nint>)NativeLibrary.GetExport(library, "glXGetProcAddress");
        }
        else
        {
            throw new PlatformNotSupportedException("Novolis.Raylib.Scene currently loads OpenGL on Windows and Linux.");
        }

        GetError = (delegate* unmanaged<uint>)Proc("glGetError");
        GetInteger = (delegate* unmanaged<uint, int*, void>)Proc("glGetIntegerv");
        Viewport = (delegate* unmanaged<int, int, int, int, void>)Proc("glViewport");
        Enable = (delegate* unmanaged<uint, void>)Proc("glEnable");
        Disable = (delegate* unmanaged<uint, void>)Proc("glDisable");
        Clear = (delegate* unmanaged<uint, void>)Proc("glClear");
        ClearColor = (delegate* unmanaged<float, float, float, float, void>)Proc("glClearColor");
        Finish = (delegate* unmanaged<void>)Proc("glFinish");
        Flush = (delegate* unmanaged<void>)Proc("glFlush");
        CreateShader = (delegate* unmanaged<uint, uint>)Proc("glCreateShader");
        ShaderSource = (delegate* unmanaged<uint, int, byte**, int*, void>)Proc("glShaderSource");
        CompileShader = (delegate* unmanaged<uint, void>)Proc("glCompileShader");
        GetShaderiv = (delegate* unmanaged<uint, uint, int*, void>)Proc("glGetShaderiv");
        GetShaderInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)Proc("glGetShaderInfoLog");
        DeleteShader = (delegate* unmanaged<uint, void>)Proc("glDeleteShader");
        CreateProgram = (delegate* unmanaged<uint>)Proc("glCreateProgram");
        AttachShader = (delegate* unmanaged<uint, uint, void>)Proc("glAttachShader");
        LinkProgram = (delegate* unmanaged<uint, void>)Proc("glLinkProgram");
        GetProgramiv = (delegate* unmanaged<uint, uint, int*, void>)Proc("glGetProgramiv");
        GetProgramInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)Proc("glGetProgramInfoLog");
        UseProgram = (delegate* unmanaged<uint, void>)Proc("glUseProgram");
        DeleteProgram = (delegate* unmanaged<uint, void>)Proc("glDeleteProgram");
        GetUniformLocation = (delegate* unmanaged<uint, byte*, int>)Proc("glGetUniformLocation");
        Uniform1i = (delegate* unmanaged<int, int, void>)Proc("glUniform1i");
        Uniform1f = (delegate* unmanaged<int, float, void>)Proc("glUniform1f");
        Uniform2f = (delegate* unmanaged<int, float, float, void>)Proc("glUniform2f");
        Uniform3f = (delegate* unmanaged<int, float, float, float, void>)Proc("glUniform3f");
        GenTextures = (delegate* unmanaged<int, uint*, void>)Proc("glGenTextures");
        BindTexture = (delegate* unmanaged<uint, uint, void>)Proc("glBindTexture");
        TexImage2D = (delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)Proc("glTexImage2D");
        TexImage3D = (delegate* unmanaged<uint, int, int, int, int, int, int, uint, uint, void*, void>)Proc("glTexImage3D");
        TexParameteri = (delegate* unmanaged<uint, uint, int, void>)Proc("glTexParameteri");
        GenerateMipmap = (delegate* unmanaged<uint, void>)Proc("glGenerateMipmap");
        DeleteTextures = (delegate* unmanaged<int, uint*, void>)Proc("glDeleteTextures");
        ActiveTexture = (delegate* unmanaged<uint, void>)Proc("glActiveTexture");
        GenFramebuffers = (delegate* unmanaged<int, uint*, void>)Proc("glGenFramebuffers");
        BindFramebuffer = (delegate* unmanaged<uint, uint, void>)Proc("glBindFramebuffer");
        FramebufferTexture2D = (delegate* unmanaged<uint, uint, uint, uint, int, void>)Proc("glFramebufferTexture2D");
        FramebufferTextureLayer = (delegate* unmanaged<uint, uint, uint, int, int, void>)Proc("glFramebufferTextureLayer");
        FramebufferRenderbuffer = (delegate* unmanaged<uint, uint, uint, uint, void>)Proc("glFramebufferRenderbuffer");
        CheckFramebufferStatus = (delegate* unmanaged<uint, uint>)Proc("glCheckFramebufferStatus");
        DeleteFramebuffers = (delegate* unmanaged<int, uint*, void>)Proc("glDeleteFramebuffers");
        DrawBuffers = (delegate* unmanaged<int, uint*, void>)Proc("glDrawBuffers");
        DrawBuffer = (delegate* unmanaged<uint, void>)Proc("glDrawBuffer");
        ReadBuffer = (delegate* unmanaged<uint, void>)Proc("glReadBuffer");
        BlitFramebuffer = (delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void>)Proc("glBlitFramebuffer");
        GenRenderbuffers = (delegate* unmanaged<int, uint*, void>)Proc("glGenRenderbuffers");
        BindRenderbuffer = (delegate* unmanaged<uint, uint, void>)Proc("glBindRenderbuffer");
        RenderbufferStorage = (delegate* unmanaged<uint, uint, int, int, void>)Proc("glRenderbufferStorage");
        DeleteRenderbuffers = (delegate* unmanaged<int, uint*, void>)Proc("glDeleteRenderbuffers");
        GenVertexArrays = (delegate* unmanaged<int, uint*, void>)Proc("glGenVertexArrays");
        BindVertexArray = (delegate* unmanaged<uint, void>)Proc("glBindVertexArray");
        DeleteVertexArrays = (delegate* unmanaged<int, uint*, void>)Proc("glDeleteVertexArrays");
        GenBuffers = (delegate* unmanaged<int, uint*, void>)Proc("glGenBuffers");
        BindBuffer = (delegate* unmanaged<uint, uint, void>)Proc("glBindBuffer");
        BufferData = (delegate* unmanaged<uint, nint, void*, uint, void>)Proc("glBufferData");
        DeleteBuffers = (delegate* unmanaged<int, uint*, void>)Proc("glDeleteBuffers");
        MapBuffer = (delegate* unmanaged<uint, uint, void*>)Proc("glMapBuffer");
        UnmapBuffer = (delegate* unmanaged<uint, byte>)Proc("glUnmapBuffer");
        PixelStorei = (delegate* unmanaged<uint, int, void>)Proc("glPixelStorei");
        EnableVertexAttribArray = (delegate* unmanaged<uint, void>)Proc("glEnableVertexAttribArray");
        VertexAttribPointer = (delegate* unmanaged<uint, int, uint, byte, int, void*, void>)Proc("glVertexAttribPointer");
        DrawArrays = (delegate* unmanaged<uint, int, int, void>)Proc("glDrawArrays");
        ReadPixels = (delegate* unmanaged<int, int, int, int, uint, uint, void*, void>)Proc("glReadPixels");
        PolygonOffset = (delegate* unmanaged<float, float, void>)Proc("glPolygonOffset");
    }

    internal delegate* unmanaged<uint> GetError;
    internal delegate* unmanaged<uint, int*, void> GetInteger;
    internal delegate* unmanaged<int, int, int, int, void> Viewport;
    internal delegate* unmanaged<uint, void> Enable;
    internal delegate* unmanaged<uint, void> Disable;
    internal delegate* unmanaged<uint, void> Clear;
    internal delegate* unmanaged<float, float, float, float, void> ClearColor;
    internal delegate* unmanaged<void> Finish;
    internal delegate* unmanaged<void> Flush;
    internal delegate* unmanaged<uint, uint> CreateShader;
    internal delegate* unmanaged<uint, int, byte**, int*, void> ShaderSource;
    internal delegate* unmanaged<uint, void> CompileShader;
    internal delegate* unmanaged<uint, uint, int*, void> GetShaderiv;
    internal delegate* unmanaged<uint, int, int*, byte*, void> GetShaderInfoLog;
    internal delegate* unmanaged<uint, void> DeleteShader;
    internal delegate* unmanaged<uint> CreateProgram;
    internal delegate* unmanaged<uint, uint, void> AttachShader;
    internal delegate* unmanaged<uint, void> LinkProgram;
    internal delegate* unmanaged<uint, uint, int*, void> GetProgramiv;
    internal delegate* unmanaged<uint, int, int*, byte*, void> GetProgramInfoLog;
    internal delegate* unmanaged<uint, void> UseProgram;
    internal delegate* unmanaged<uint, void> DeleteProgram;
    internal delegate* unmanaged<uint, byte*, int> GetUniformLocation;
    internal delegate* unmanaged<int, int, void> Uniform1i;
    internal delegate* unmanaged<int, float, void> Uniform1f;
    internal delegate* unmanaged<int, float, float, void> Uniform2f;
    internal delegate* unmanaged<int, float, float, float, void> Uniform3f;
    internal delegate* unmanaged<int, uint*, void> GenTextures;
    internal delegate* unmanaged<uint, uint, void> BindTexture;
    internal delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> TexImage2D;
    internal delegate* unmanaged<uint, int, int, int, int, int, int, uint, uint, void*, void> TexImage3D;
    internal delegate* unmanaged<uint, uint, int, void> TexParameteri;
    internal delegate* unmanaged<uint, void> GenerateMipmap;
    internal delegate* unmanaged<int, uint*, void> DeleteTextures;
    internal delegate* unmanaged<uint, void> ActiveTexture;
    internal delegate* unmanaged<int, uint*, void> GenFramebuffers;
    internal delegate* unmanaged<uint, uint, void> BindFramebuffer;
    internal delegate* unmanaged<uint, uint, uint, uint, int, void> FramebufferTexture2D;
    internal delegate* unmanaged<uint, uint, uint, int, int, void> FramebufferTextureLayer;
    internal delegate* unmanaged<uint, uint, uint, uint, void> FramebufferRenderbuffer;
    internal delegate* unmanaged<uint, uint> CheckFramebufferStatus;
    internal delegate* unmanaged<int, uint*, void> DeleteFramebuffers;
    internal delegate* unmanaged<int, uint*, void> DrawBuffers;
    internal delegate* unmanaged<uint, void> DrawBuffer;
    internal delegate* unmanaged<uint, void> ReadBuffer;
    internal delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void> BlitFramebuffer;
    internal delegate* unmanaged<int, uint*, void> GenRenderbuffers;
    internal delegate* unmanaged<uint, uint, void> BindRenderbuffer;
    internal delegate* unmanaged<uint, uint, int, int, void> RenderbufferStorage;
    internal delegate* unmanaged<int, uint*, void> DeleteRenderbuffers;
    internal delegate* unmanaged<int, uint*, void> GenVertexArrays;
    internal delegate* unmanaged<uint, void> BindVertexArray;
    internal delegate* unmanaged<int, uint*, void> DeleteVertexArrays;
    internal delegate* unmanaged<int, uint*, void> GenBuffers;
    internal delegate* unmanaged<uint, uint, void> BindBuffer;
    internal delegate* unmanaged<uint, nint, void*, uint, void> BufferData;
    internal delegate* unmanaged<int, uint*, void> DeleteBuffers;
    internal delegate* unmanaged<uint, uint, void*> MapBuffer;
    internal delegate* unmanaged<uint, byte> UnmapBuffer;
    internal delegate* unmanaged<uint, int, void> PixelStorei;
    internal delegate* unmanaged<uint, void> EnableVertexAttribArray;
    internal delegate* unmanaged<uint, int, uint, byte, int, void*, void> VertexAttribPointer;
    internal delegate* unmanaged<uint, int, int, void> DrawArrays;
    internal delegate* unmanaged<int, int, int, int, uint, uint, void*, void> ReadPixels;
    internal delegate* unmanaged<float, float, void> PolygonOffset;

    internal uint GenTexture()
    {
        uint id = 0;
        GenTextures(1, &id);
        return id;
    }

    internal uint GenFramebuffer()
    {
        uint id = 0;
        GenFramebuffers(1, &id);
        return id;
    }

    internal uint GenRenderbuffer()
    {
        uint id = 0;
        GenRenderbuffers(1, &id);
        return id;
    }

    internal uint GenVertexArray()
    {
        uint id = 0;
        GenVertexArrays(1, &id);
        return id;
    }

    internal uint GenBuffer()
    {
        uint id = 0;
        GenBuffers(1, &id);
        return id;
    }

    internal void DeleteTexture(uint id) => DeleteTextures(1, &id);
    internal void DeleteFramebuffer(uint id) => DeleteFramebuffers(1, &id);
    internal void DeleteRenderbuffer(uint id) => DeleteRenderbuffers(1, &id);

    internal int Uniform(uint program, string name)
    {
        var bytes = Encoding.ASCII.GetBytes(name + "\0");
        fixed (byte* p = bytes)
            return GetUniformLocation(program, p);
    }

    internal void Uniform3(uint program, string name, Vector3 value) =>
        Uniform3f(Uniform(program, name), value.X, value.Y, value.Z);

    internal uint Compile(string vertex, string fragment)
    {
        var program = CreateProgram();
        CompileStage(program, VertexShader, vertex);
        CompileStage(program, FragmentShader, fragment);
        LinkProgram(program);
        int linked;
        GetProgramiv(program, LinkStatus, &linked);
        if (linked == 0)
            throw new InvalidDataException(ProgramLog(program));
        return program;
    }

    internal void Check()
    {
        var error = GetError();
        if (error != 0)
            throw new InvalidOperationException($"OpenGL error 0x{error:X}");
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        if (library != 0)
            NativeLibrary.Free(library);
    }

    void CompileStage(uint program, uint type, string source)
    {
        var shader = CreateShader(type);
        var bytes = Encoding.ASCII.GetBytes(source + "\0");
        fixed (byte* p = bytes)
        {
            byte* ptr = p;
            ShaderSource(shader, 1, &ptr, null);
        }

        CompileShader(shader);
        int ok;
        GetShaderiv(shader, CompileStatus, &ok);
        if (ok == 0)
            throw new InvalidDataException(ShaderLog(shader));
        AttachShader(program, shader);
        DeleteShader(shader);
    }

    string ShaderLog(uint shader)
    {
        var buffer = stackalloc byte[2048];
        int length;
        GetShaderInfoLog(shader, 2048, &length, buffer);
        return Encoding.ASCII.GetString(buffer, Math.Max(length, 0));
    }

    string ProgramLog(uint program)
    {
        var buffer = stackalloc byte[2048];
        int length;
        GetProgramInfoLog(program, 2048, &length, buffer);
        return Encoding.ASCII.GetString(buffer, Math.Max(length, 0));
    }

    nint Proc(string name)
    {
        nint address = 0;
        var utf8 = Encoding.ASCII.GetBytes(name + "\0");
        fixed (byte* p = utf8)
            address = getProc(p);
        if (address == 0)
            NativeLibrary.TryGetExport(library, name, out address);
        if (address == 0)
            throw new InvalidOperationException("Missing OpenGL entry point " + name);
        return address;
    }
}
