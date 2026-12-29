using System.Collections.Concurrent;
using System.Diagnostics;

namespace Novolis.Raylib.Scene;

/// <summary>Offline frame-indexed H.264 capture through FFmpeg on PATH.</summary>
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
        if ((renderer.Width & 1) != 0 || (renderer.Height & 1) != 0)
            throw new ArgumentException("Video capture needs even width and height.", nameof(renderer));

        using var encoder = Encoder.Start(renderer, output, fps);
        int bytes = renderer.Nv12FrameBytes;
        renderer.QueueNv12(camera(0));
        for (int i = 1; i < frames; i++)
        {
            cancellation.ThrowIfCancellationRequested();
            renderer.QueueNv12(camera(i));
            Submit(renderer, encoder, bytes);
        }

        Submit(renderer, encoder, bytes);
        encoder.Finish();
    }

    static void Submit(GpuSceneRenderer renderer, Encoder encoder, int bytes)
    {
        var nv12 = encoder.Rent(bytes);
        renderer.ReadNv12(nv12);
        encoder.Submit(nv12);
    }

    sealed class Encoder : IDisposable
    {
        readonly string path, temp;
        readonly Process encoder;
        readonly Stream stream;
        readonly Task drain;
        readonly StringBuilderHolder errors = new();
        readonly BlockingCollection<byte[]> pending = new(boundedCapacity: 2);
        readonly ConcurrentBag<byte[]> pool = [];
        readonly Thread writer;
        Exception? writerError;
        bool finished;

        Encoder(GpuSceneRenderer renderer, string output, int fps, string codec)
        {
            path = Path.GetFullPath(output);
            temp = path + "." + Guid.NewGuid().ToString("N") + ".mp4";
            var info = new ProcessStartInfo(SceneFfmpeg.Executable)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardError = true,
            };
            foreach (var arg in new[]
                     {
                         "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "nv12",
                         "-s", $"{renderer.Width}x{renderer.Height}",
                         "-framerate", fps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                         "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709",
                         "-color_range", "tv", "-i", "pipe:0",
                     })
                info.ArgumentList.Add(arg);
            foreach (var arg in SceneFfmpeg.CodecArguments(codec))
                info.ArgumentList.Add(arg);
            foreach (var arg in new[] { "-pix_fmt", "yuv420p", "-movflags", "+faststart", temp })
                info.ArgumentList.Add(arg);

            encoder = Process.Start(info) ?? throw new IOException("Unable to start ffmpeg");
            stream = encoder.StandardInput.BaseStream;
            drain = DrainAsync(encoder.StandardError, errors);
            writer = new Thread(WriteLoop)
            {
                IsBackground = true,
                Name = "SceneVideo.Encoder",
            };
            writer.Start();
        }

        public static Encoder Start(GpuSceneRenderer renderer, string output, int fps)
        {
            var codec = SceneFfmpeg.Codec;
            try
            {
                var encoder = new Encoder(renderer, output, fps, codec);
                if (!encoder.encoder.HasExited)
                    return encoder;
                encoder.Dispose();
            }
            catch (Exception) when (codec != "libx264")
            {
                /* retry with software encode */
            }

            if (codec != "libx264")
            {
                SceneFfmpeg.ForgetCodec();
                return new Encoder(renderer, output, fps, "libx264");
            }

            throw new IOException("Unable to start ffmpeg");
        }

        public byte[] Rent(int bytes)
        {
            ThrowIfWriterFailed();
            return pool.TryTake(out var buffer) && buffer.Length == bytes
                ? buffer
                : GC.AllocateArray<byte>(bytes, pinned: true);
        }

        public void Submit(byte[] nv12)
        {
            ThrowIfWriterFailed();
            pending.Add(nv12);
        }

        public void WriteLoop()
        {
            try
            {
                foreach (var frame in pending.GetConsumingEnumerable())
                {
                    if (encoder.HasExited)
                        throw new IOException(EncoderExitMessage());
                    stream.Write(frame, 0, frame.Length);
                    pool.Add(frame);
                }
            }
            catch (Exception ex)
            {
                writerError = ex;
            }
        }

        public void Finish()
        {
            pending.CompleteAdding();
            writer.Join();
            ThrowIfWriterFailed();
            stream.Close();
            encoder.WaitForExit();
            drain.Wait(TimeSpan.FromSeconds(5));
            if (encoder.ExitCode != 0)
                throw new IOException(EncoderExitMessage());
            File.Move(temp, path, true);
            finished = true;
        }

        public void Dispose()
        {
            if (!pending.IsAddingCompleted)
                pending.CompleteAdding();
            if (writer.IsAlive)
                writer.Join(TimeSpan.FromSeconds(2));
            if (!encoder.HasExited)
            {
                encoder.Kill();
                encoder.WaitForExit();
            }

            stream.Dispose();
            encoder.Dispose();
            pending.Dispose();
            if (!finished && File.Exists(temp))
                File.Delete(temp);
        }

        void ThrowIfWriterFailed()
        {
            if (writerError is not null)
                throw new IOException("ffmpeg write failed", writerError);
            if (encoder.HasExited && encoder.ExitCode != 0)
                throw new IOException(EncoderExitMessage());
        }

        string EncoderExitMessage()
        {
            var detail = errors.Text.Trim();
            return detail.Length == 0
                ? $"ffmpeg exited with {encoder.ExitCode}"
                : $"ffmpeg exited with {encoder.ExitCode}: {detail}";
        }

        static async Task DrainAsync(StreamReader reader, StringBuilderHolder holder)
        {
            try
            {
                holder.Text = await reader.ReadToEndAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                /* encoder already exited */
            }
        }

        sealed class StringBuilderHolder
        {
            public string Text = "";
        }
    }
}
