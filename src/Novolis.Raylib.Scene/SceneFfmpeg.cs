using System.Diagnostics;

namespace Novolis.Raylib.Scene;

/// <summary>Locates FFmpeg and picks a working H.264 encoder.</summary>
internal static class SceneFfmpeg
{
    static readonly string[] HardwareCodecs = ["h264_nvenc", "h264_qsv", "h264_amf", "h264_mf"];
    static string? cachedCodec;
    static string? cachedPath;

    internal static string Executable => cachedPath ??= Find() ?? "ffmpeg";

    internal static string Codec => cachedCodec ??= LoadOrSelectCodec(Executable);

    internal static void ForgetCodec()
    {
        cachedCodec = null;
        try
        {
            var path = CachePath();
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception)
        {
            /* cache is optional */
        }
    }

    internal static IReadOnlyList<string> CodecArguments(string codec) => codec switch
    {
        "h264_nvenc" => ["-c:v", "h264_nvenc", "-preset", "fast", "-cq", "16"],
        "h264_qsv" => ["-c:v", "h264_qsv", "-preset", "fast", "-global_quality", "16"],
        "h264_amf" => ["-c:v", "h264_amf", "-quality", "balanced", "-qp_i", "16", "-qp_p", "16"],
        "h264_mf" => ["-c:v", "h264_mf", "-b:v", "8M"],
        _ => ["-c:v", "libx264", "-preset", "fast", "-crf", "16"],
    };

    internal static IEnumerable<string> ParseEncoders(string listing)
    {
        foreach (var raw in listing.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line.Length < 8 || line[0] != 'V')
                continue;
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                yield return parts[1];
        }
    }

    internal static string SelectCodec(string ffmpeg) =>
        SelectCodec(ParseEncoders(Run(ffmpeg, ["-hide_banner", "-encoders"])), codec => Probe(ffmpeg, codec));

    internal static string SelectCodec(IEnumerable<string> listed, Func<string, bool> probe)
    {
        var available = listed as HashSet<string> ?? new HashSet<string>(listed, StringComparer.Ordinal);
        foreach (var codec in HardwareCodecs)
        {
            if (available.Contains(codec) && probe(codec))
                return codec;
        }

        return "libx264";
    }

    internal static string LoadOrSelectCodec(string ffmpeg)
    {
        if (TryReadCache(ffmpeg, out var cached))
            return cached;
        var codec = SelectCodec(ffmpeg);
        WriteCache(ffmpeg, codec);
        return codec;
    }

    internal static bool TryReadCache(string ffmpeg, out string codec)
    {
        codec = "";
        try
        {
            var path = CachePath();
            if (!File.Exists(path))
                return false;
            var lines = File.ReadAllLines(path);
            if (lines.Length < 3)
                return false;
            if (!string.Equals(lines[0], ffmpeg, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.Equals(lines[1], Stamp(ffmpeg), StringComparison.Ordinal))
                return false;
            if (string.IsNullOrWhiteSpace(lines[2]))
                return false;
            codec = lines[2].Trim();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    static void WriteCache(string ffmpeg, string codec)
    {
        try
        {
            var path = CachePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, [ffmpeg, Stamp(ffmpeg), codec]);
        }
        catch (Exception)
        {
            /* cache is optional */
        }
    }

    static string CachePath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Novolis", "Raylib.Scene", "h264-encoder.txt");

    static string Stamp(string ffmpeg)
    {
        try
        {
            return File.Exists(ffmpeg) ? File.GetLastWriteTimeUtc(ffmpeg).Ticks.ToString() : "path";
        }
        catch (Exception)
        {
            return "path";
        }
    }

    static bool Probe(string ffmpeg, string codec)
    {
        try
        {
            var args = new List<string>
            {
                "-hide_banner", "-loglevel", "error",
                "-f", "lavfi", "-i", "color=c=black:s=256x256:r=1",
                "-frames:v", "1",
            };
            args.AddRange(CodecArguments(codec));
            args.AddRange(["-pix_fmt", "yuv420p", "-f", "null", "-"]);
            return RunExit(ffmpeg, args) == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    static string? Find()
    {
        try
        {
            var finder = OperatingSystem.IsWindows() ? "where" : "which";
            var output = Run(finder, ["ffmpeg"]);
            var line = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrWhiteSpace(line) ? File.Exists("ffmpeg") ? "ffmpeg" : null : line.Trim().Trim('"');
        }
        catch (Exception)
        {
            return null;
        }
    }

    static string Run(string file, IReadOnlyList<string> args)
    {
        var info = StartInfo(file, args);
        using var process = Process.Start(info) ?? throw new IOException("Unable to start " + file);
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
    }

    static int RunExit(string file, IReadOnlyList<string> args)
    {
        var info = StartInfo(file, args);
        using var process = Process.Start(info) ?? throw new IOException("Unable to start " + file);
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        _ = stdout.GetAwaiter().GetResult();
        _ = stderr.GetAwaiter().GetResult();
        return process.ExitCode;
    }

    static ProcessStartInfo StartInfo(string file, IReadOnlyList<string> args)
    {
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);
        return info;
    }
}
