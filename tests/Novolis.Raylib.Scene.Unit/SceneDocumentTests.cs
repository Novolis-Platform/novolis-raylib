using System.Numerics;
using Novolis.Raylib.Scene;

namespace Novolis.Raylib.Scene.Unit;

public class SceneDocumentTests
{
    [Test]
    public async Task Box_mesh_is_valid()
    {
        var box = ScenePrimitives.Box(new Vector3(1, 2, 3));
        box.Validate();
        await Assert.That(box.Indices.Length).IsEqualTo(36);
        await Assert.That(box.Vertices.Length).IsEqualTo(8);
    }

    [Test]
    public async Task Rejects_uv_count_mismatch()
    {
        var box = ScenePrimitives.Box(Vector3.One);
        var part = new ScenePart
        {
            Vertices = box.Vertices,
            Indices = box.Indices,
            Material = new SceneMaterial { Uv = [Vector2.Zero] },
        };
        await Assert.That(() => part.Validate()).Throws<ArgumentException>();
    }

    [Test]
    public async Task Rejects_more_than_sixteen_volumes()
    {
        var volumes = Enumerable.Range(0, 17)
            .Select(_ => new AmbientVolume(Vector3.Zero, Vector3.One, Vector3.One))
            .ToArray();
        var scene = new SceneDocument
        {
            Parts = [ScenePrimitives.Ground(2)],
            Volumes = volumes,
        };
        await Assert.That(() => scene.Validate()).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task FromFovY_sets_a_positive_lens()
    {
        var camera = SceneCamera.FromFovY("hero", new Vector3(0, 1, 4), Vector3.Zero, 50, 16f / 9f);
        await Assert.That(camera.LensMm).IsGreaterThan(0);
        await Assert.That(camera.Name).IsEqualTo("hero");
    }
}
