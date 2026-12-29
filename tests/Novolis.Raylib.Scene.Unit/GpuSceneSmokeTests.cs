using System.Numerics;
using Novolis.Raylib.Scene;

namespace Novolis.Raylib.Scene.Unit;

[NotInParallel("raylib-glfw")]
public class GpuSceneSmokeTests
{
    [Test]
    public async Task Offscreen_still_writes_a_png_when_native_tests_are_enabled()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("NOVOLIS_RAYLIB_NATIVE_TESTS"), "1", StringComparison.Ordinal))
        {
            Skip.Test("Set NOVOLIS_RAYLIB_NATIVE_TESTS=1 to capture a GPU still.");
            return;
        }

        var folder = Path.Combine(Path.GetTempPath(), "novolis-raylib-scene-smoke");
        Directory.CreateDirectory(folder);
        var scene = new SceneDocument
        {
            Parts =
            [
                ScenePrimitives.Ground(6),
                ScenePrimitives.Box(new Vector3(1.1f, 0.7f, 1.8f), new Vector3(0.78f, 0.28f, 0.14f)),
            ],
            Lights = [new SceneLight(new Vector3(2.4f, 3.2f, 1.6f), Vector3.Zero, 70)],
        };
        SceneStills.Render(folder, scene, [new SceneCamera("hero", new Vector3(3.2f, 1.8f, 3.6f), new Vector3(0, 0.3f, 0))], 320, 180);
        var png = Path.Combine(folder, "hero.png");
        await Assert.That(File.Exists(png)).IsTrue();
        await Assert.That(new FileInfo(png).Length).IsGreaterThan(200);
    }

    [Test]
    public async Task Offscreen_video_writes_an_mp4_when_native_tests_are_enabled()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("NOVOLIS_RAYLIB_NATIVE_TESTS"), "1", StringComparison.Ordinal))
        {
            Skip.Test("Set NOVOLIS_RAYLIB_NATIVE_TESTS=1 to capture a GPU video.");
            return;
        }

        var folder = Path.Combine(Path.GetTempPath(), "novolis-raylib-scene-smoke");
        Directory.CreateDirectory(folder);
        var output = Path.Combine(folder, "orbit.mp4");
        if (File.Exists(output))
            File.Delete(output);

        var scene = new SceneDocument
        {
            Parts =
            [
                ScenePrimitives.Ground(6),
                ScenePrimitives.Box(new Vector3(1.1f, 0.7f, 1.8f), new Vector3(0.78f, 0.28f, 0.14f)),
            ],
            Lights = [new SceneLight(new Vector3(2.4f, 3.2f, 1.6f), Vector3.Zero, 70)],
        };
        SceneVideo.Record(scene, folder, output, 320, 180,
            SceneMoves.Orbit(Vector3.Zero, radius: 4, height: 1.8f, seconds: 0.25f), fps: 8);
        await Assert.That(File.Exists(output)).IsTrue();
        await Assert.That(new FileInfo(output).Length).IsGreaterThan(200);
    }
}
