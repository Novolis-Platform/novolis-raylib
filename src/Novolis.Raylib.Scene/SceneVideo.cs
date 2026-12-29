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

        using var gpu = NvencEncoder.TryStart(renderer, output, fps);
        if (gpu is not null)
        {
            for (int i = 0; i < frames; i++)
            {
                cancellation.ThrowIfCancellationRequested();
                renderer.DrawNv12(camera(i));
                int slot = gpu.Acquire();
                gpu.Copy(renderer.Nv12Texture, slot);
                gpu.Submit(slot);
            }

            gpu.Finish();
            return;
        }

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

    sealed class NvencEncoder : IDisposable
    {
        readonly string path, temp;
        readonly Process muxer;
        readonly Stream stream;
        readonly Task drain;
        readonly StringBuilderHolder errors = new();
        readonly SceneNvenc.Session session;
        readonly BlockingCollection<int> pending = new(boundedCapacity: 2);
        readonly BlockingCollection<int> free = new(new ConcurrentQueue<int>([0, 1]));
        readonly Thread writer;
        Exception? writerError;
        bool finished;

        NvencEncoder(GpuSceneRenderer renderer, string output, int fps, SceneNvenc.Session session)
        {
            this.session = session;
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
                         "-loglevel", "error", "-f", "h264",
                         "-framerate", fps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                         "-i", "pipe:0", "-c", "copy", "-movflags", "+faststart", temp,
                     })
                info.ArgumentList.Add(arg);

            muxer = Process.Start(info) ?? throw new IOException("Unable to start ffmpeg");
            stream = muxer.StandardInput.BaseStream;
            drain = DrainAsync(muxer.StandardError, errors);
            writer = new Thread(WriteLoop)
            {
                IsBackground = true,
                Name = "SceneVideo.Nvenc",
            };
            writer.Start();
        }

        public static NvencEncoder? TryStart(GpuSceneRenderer renderer, string output, int fps)
        {
            var session = SceneNvenc.TryOpen(renderer.Width, renderer.Height, fps);
            if (session is null)
                return null;

            try
            {
                var encoder = new NvencEncoder(renderer, output, fps, session);
                if (!encoder.muxer.HasExited)
                    return encoder;
                encoder.Dispose();
            }
            catch (Exception)
            {
                session.Dispose();
            }

            return null;
        }

        public int Acquire()
        {
            while (true)
            {
                ThrowIfWriterFailed();
                if (free.TryTake(out int slot, 50))
                    return slot;
            }
        }

        public void Copy(uint texture, int slot) => session.Copy(texture, slot);

        public void Submit(int slot)
        {
            ThrowIfWriterFailed();
            pending.Add(slot);
        }

        public void Finish()
        {
            pending.CompleteAdding();
            writer.Join();
            ThrowIfWriterFailed();
            var packet = session.Flush();
            if (packet.Length > 0)
                stream.Write(packet);
            stream.Close();
            muxer.WaitForExit();
            drain.Wait(TimeSpan.FromSeconds(5));
            if (muxer.ExitCode != 0)
                throw new IOException(MuxerExitMessage());
            File.Move(temp, path, true);
            finished = true;
        }

        void WriteLoop()
        {
            try
            {
                foreach (int slot in pending.GetConsumingEnumerable())
                {
                    if (muxer.HasExited)
                        throw new IOException(MuxerExitMessage());
                    var packet = session.Encode(slot);
                    if (packet.Length > 0)
                        stream.Write(packet);
                    free.Add(slot);
                }
            }
            catch (Exception ex)
            {
                writerError = ex;
            }
        }

        public void Dispose()
        {
            if (!pending.IsAddingCompleted)
                pending.CompleteAdding();
            if (writer.IsAlive)
                writer.Join(TimeSpan.FromSeconds(2));
            session.Dispose();
            if (!muxer.HasExited)
            {
                muxer.Kill();
                muxer.WaitForExit();
            }

            stream.Dispose();
            muxer.Dispose();
            pending.Dispose();
            free.Dispose();
            if (!finished && File.Exists(temp))
                File.Delete(temp);
        }

        void ThrowIfWriterFailed()
        {
            if (writerError is not null)
                throw new IOException("NVENC write failed", writerError);
            if (muxer.HasExited && muxer.ExitCode != 0)
                throw new IOException(MuxerExitMessage());
        }

        string MuxerExitMessage()
        {
            var detail = errors.Text.Trim();
            return detail.Length == 0
                ? $"ffmpeg exited with {muxer.ExitCode}"
                : $"ffmpeg exited with {muxer.ExitCode}: {detail}";
        }

        static async Task DrainAsync(StreamReader reader, StringBuilderHolder holder)
        {
            try
            {
                holder.Text = await reader.ReadToEndAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                /* muxer already exited */
            }
        }

        sealed class StringBuilderHolder
        {
            public string Text = "";
        }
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
