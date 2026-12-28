using System.Diagnostics;

namespace Novolis.Raylib.Scene;

/// <summary>Offline frame-indexed capture through FFmpeg on PATH.</summary>
public static class SceneVideo
{
    /// <summary>Record a timed camera move. Frame count is duration times <paramref name="fps"/>.</summary>
    public static void Record(GpuSceneRenderer renderer, string output, ISceneMove move, int fps = 24,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fps);
        int frames = Math.Max(1, (int)MathF.Round(move.DurationSeconds * fps));
        Encode(renderer, output, fps, frames, i => move.At(i / (float)fps), cancellation);
    }

    /// <summary>Upload the scene, record <paramref name="move"/>, and dispose the renderer.</summary>
    public static void Record(SceneDocument scene, string textureFolder, string output, int width, int height,
        ISceneMove move, int fps = 24, int scale = 1, CancellationToken cancellation = default)
    {
        using var renderer = new GpuSceneRenderer(scene, textureFolder, width, height, scale);
        Record(renderer, output, move, fps, cancellation);
    }

    /// <summary>Encode clean frames. Use even dimensions for 4:2:0 H.264.</summary>
    public static void Encode(GpuSceneRenderer renderer, string output, int fps, int frames,
        Func<int, SceneCamera> camera, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentException.ThrowIfNullOrWhiteSpace(output);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fps);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frames);

        using var encoder = new Encoder(renderer, output, fps);
        var pixels = new byte[checked(renderer.Width * renderer.Height * 4)];
        for (int i = 0; i < frames; i++)
        {
            cancellation.ThrowIfCancellationRequested();
            renderer.Draw(camera(i), pixels);
            encoder.Write(pixels);
        }

        encoder.Finish();
    }

    sealed class Encoder : IDisposable
    {
        readonly string path, temp;
        readonly Process encoder;
        readonly Stream stream;

        public Encoder(GpuSceneRenderer renderer, string output, int fps)
        {
            path = Path.GetFullPath(output);
            temp = path + "." + Guid.NewGuid().ToString("N") + ".mp4";
            var info = new ProcessStartInfo("ffmpeg")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
            };
            foreach (var arg in new[]
                     {
                         "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba",
                         "-s", $"{renderer.Width}x{renderer.Height}",
                         "-framerate", fps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                         "-i", "pipe:0", "-vf", "vflip", "-c:v", "libx264", "-preset", "fast",
                         "-crf", "16", "-pix_fmt", "yuv420p", "-movflags", "+faststart", temp,
                     })
                info.ArgumentList.Add(arg);
            encoder = Process.Start(info) ?? throw new IOException("Unable to start ffmpeg");
            stream = encoder.StandardInput.BaseStream;
        }

        public void Write(byte[] data) => stream.Write(data);

        public void Finish()
        {
            stream.Close();
            encoder.WaitForExit();
            if (encoder.ExitCode != 0)
                throw new IOException($"ffmpeg exited with {encoder.ExitCode}");
            File.Move(temp, path, true);
        }

        public void Dispose()
        {
            if (!encoder.HasExited)
            {
                encoder.Kill();
                encoder.WaitForExit();
            }

            stream.Dispose();
            encoder.Dispose();
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }
}
