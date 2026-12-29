using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Low-frequency, camera-independent bounce stored in a bounded world grid.</summary>
internal sealed unsafe class RadianceGrid
{
    readonly Vector3 origin, extent;
    readonly int w, h, d;
    Vector3[] energy;

    public RadianceGrid(IEnumerable<Vector3> sources)
    {
        var lo = new Vector3(float.MaxValue);
        var hi = new Vector3(float.MinValue);
        foreach (var pos in sources.Append(Vector3.Zero))
        {
            lo = Vector3.Min(lo, pos);
            hi = Vector3.Max(hi, pos);
        }

        origin = lo - new Vector3(5);
        extent = hi + new Vector3(5) - origin;
        var dimensions = Vector3.Clamp(extent * 4, new Vector3(4), new Vector3(320));
        (w, h, d) = ((int)dimensions.X, (int)dimensions.Y, (int)dimensions.Z);
        energy = new Vector3[w * h * d];
    }

    public void Scatter(Vector3 source, Vector3 axis, Vector3 right, Vector3 flux, float[] depth, int size, float lens)
    {
        var up = Vector3.Cross(axis, right);
        int stride = System.Math.Max(2, size / 192);
        float invLens = 1f / System.MathF.Max(lens, .04f);
        float sampleWeight = stride * stride;
        for (int j = stride / 2; j < size; j += stride)
        for (int i = stride / 2; i < size; i += stride)
        {
            float z = .02f / (1.0002f - depth[j * size + i]);
            if (z > 15 || z < .045f)
                continue;
            Vector3 dir = axis + right * ((2 * (i + .5f) / size - 1) * invLens) + up * ((2 * (j + .5f) / size - 1) * invLens);
            var cell = (source + dir * (z - .05f) - origin) / extent * new Vector3(w, h, d);
            int x = (int)cell.X, y = (int)cell.Y, t = (int)cell.Z;
            if (x < 0 || x >= w || y < 0 || y >= h || t < 0 || t >= d)
                continue;
            float r = dir.LengthSquared();
            energy[(t * h + y) * w + x] += flux * (sampleWeight / (lens * lens * size * size * System.MathF.PI * r * r));
        }
    }

    public uint Upload(Gl gl, uint program)
    {
        var scratch = new Vector3[energy.Length];
        for (int pass = 0; pass < 2; pass++)
        foreach (var (step, length) in new[] { (1, w), (w, h), (w * h, d) })
        {
            Parallel.For(0, d, z =>
            {
                for (int i = z * w * h; i < (z + 1) * w * h; i++)
                {
                    int k = i / step % length;
                    var sum = Vector3.Zero;
                    for (int j = Math.Max(-3, -k); j <= Math.Min(3, length - 1 - k); j++)
                        sum += energy[i + j * step] * (4 - Math.Abs(j));
                    scratch[i] = sum / 16;
                }
            });
            (scratch, energy) = (energy, scratch);
        }

        gl.UseProgram(program);
        gl.Uniform3(program, "gridOrigin", origin);
        gl.Uniform3(program, "gridExtent", extent);
        gl.Uniform1i(gl.Uniform(program, "irradiance"), 4);
        var tex = gl.GenTexture();
        gl.BindTexture(Gl.Texture3D, tex);
        fixed (Vector3* data = energy)
            gl.TexImage3D(Gl.Texture3D, 0, (int)Gl.Rgb16f, w, h, d, 0, Gl.Rgb, Gl.Float, data);
        gl.TexParameteri(Gl.Texture3D, Gl.TextureMinFilter, (int)Gl.Linear);
        gl.TexParameteri(Gl.Texture3D, Gl.TextureMagFilter, (int)Gl.Linear);
        return tex;
    }
}
