using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>One indexed triangle mesh with a base colour and finish.</summary>
public sealed class ScenePart
{
    /// <summary>World-space vertex positions.</summary>
    public required Vector3[] Vertices { get; init; }

    /// <summary>Triangle indices, three per face.</summary>
    public required int[] Indices { get; init; }

    /// <summary>Untextured albedo in 0..1.</summary>
    public Vector3 Color { get; init; } = new(0.64f, 0.72f, 0.75f);

    /// <summary>Finish applied to every triangle of this part.</summary>
    public SceneMaterial Material { get; init; } = new();

    /// <summary>
    /// Optional per-vertex normals. When present, the GPU path shades smoothly
    /// instead of using one face normal per triangle.
    /// </summary>
    public Vector3[]? Normals { get; init; }

    /// <summary>Throws when the mesh or UVs cannot be uploaded.</summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Vertices);
        ArgumentNullException.ThrowIfNull(Indices);
        if (Indices.Length % 3 != 0)
            throw new ArgumentException("Index count must be a multiple of 3.", nameof(Indices));
        foreach (var index in Indices)
        {
            if ((uint)index >= (uint)Vertices.Length)
                throw new ArgumentOutOfRangeException(nameof(Indices), "Index is outside the vertex list.");
        }

        if (Normals is { } normals && normals.Length != Vertices.Length)
            throw new ArgumentException("Normal count must match vertices.", nameof(Normals));

        var uv = Material.Uv;
        if (uv is null)
            return;
        if (uv.Length != Indices.Length && uv.Length != Vertices.Length)
            throw new ArgumentException("UV count must match indices or vertices.", nameof(Material));
    }
}
