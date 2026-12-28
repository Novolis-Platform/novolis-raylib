using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Simple meshes for labs, tests, and placeholders.</summary>
public static class ScenePrimitives
{
    /// <summary>Axis-aligned box centred at the origin.</summary>
    public static ScenePart Box(Vector3 size, Vector3? color = null, SceneMaterial? material = null)
    {
        if (size.X <= 0 || size.Y <= 0 || size.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        var h = size * 0.5f;
        Vector3[] vertices =
        [
            new(-h.X, -h.Y, -h.Z), new(h.X, -h.Y, -h.Z), new(h.X, h.Y, -h.Z), new(-h.X, h.Y, -h.Z),
            new(-h.X, -h.Y, h.Z), new(h.X, -h.Y, h.Z), new(h.X, h.Y, h.Z), new(-h.X, h.Y, h.Z),
        ];
        int[] indices =
        [
            0, 2, 1, 0, 3, 2,
            4, 5, 6, 4, 6, 7,
            0, 1, 5, 0, 5, 4,
            3, 7, 6, 3, 6, 2,
            0, 4, 7, 0, 7, 3,
            1, 2, 6, 1, 6, 5,
        ];
        return new ScenePart
        {
            Vertices = vertices,
            Indices = indices,
            Color = color ?? new Vector3(0.72f, 0.74f, 0.76f),
            Material = material ?? new SceneMaterial(),
        };
    }

    /// <summary>Horizontal quad on Y = 0, centred at the origin.</summary>
    public static ScenePart Ground(float size, Vector3? color = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        float h = size * 0.5f;
        return new ScenePart
        {
            Vertices = [new(-h, 0, -h), new(h, 0, -h), new(h, 0, h), new(-h, 0, h)],
            Indices = [0, 1, 2, 0, 2, 3],
            Color = color ?? new Vector3(0.35f, 0.38f, 0.40f),
        };
    }
}
