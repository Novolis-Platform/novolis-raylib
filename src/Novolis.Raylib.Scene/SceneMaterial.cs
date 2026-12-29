using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Metallic-roughness finish for one scene part.</summary>
public sealed class SceneMaterial
{
    /// <summary>Metalness in 0..1.</summary>
    public float Metallic { get; init; } = 0.28f;

    /// <summary>Roughness in 0..1.</summary>
    public float Roughness { get; init; } = 0.38f;

    /// <summary>Self-illumination added after lighting.</summary>
    public float Emission { get; init; }

    /// <summary>
    /// Emission colour. Black falls back to the part albedo so older finishes
    /// that only set <see cref="Emission"/> keep their previous glow.
    /// </summary>
    public Vector3 EmissionColor { get; init; }

    /// <summary>Clearcoat strength in 0..1.</summary>
    public float Coat { get; init; }

    /// <summary>Grazing sheen in 0..1.</summary>
    public float Sheen { get; init; }

    /// <summary>Surface grain period in millimetres. Zero disables grain.</summary>
    public float GrainMm { get; init; }

    /// <summary>Normal relief in millimetres. Zero disables relief.</summary>
    public float ReliefMm { get; init; }

    /// <summary>See-through transmission in 0..1.</summary>
    public float Transmission { get; init; }

    /// <summary>Index of refraction. Dielectric Fresnel uses this value.</summary>
    public float Ior { get; init; } = 1.5f;

    /// <summary>Coverage in 0..1. Values below 1 increase transmission.</summary>
    public float Alpha { get; init; } = 1f;

    /// <summary>Specular stretch in -1..1.</summary>
    public float Anisotropy { get; init; }

    /// <summary>Beer-Lambert style absorption. Zero leaves the albedo unchanged.</summary>
    public float Absorption { get; init; }

    /// <summary>Optional colour texture path, absolute or relative to the texture folder.</summary>
    public string? Texture { get; init; }

    /// <summary>Optional height/bump texture path. Red channel is height.</summary>
    public string? BumpTexture { get; init; }

    /// <summary>Optional tangent-space normal texture path.</summary>
    public string? NormalTexture { get; init; }

    /// <summary>
    /// Optional UVs. Length may match indices (one UV per corner) or vertices (one UV per vertex).
    /// </summary>
    public Vector2[]? Uv { get; init; }

    /// <summary>UV origin. Look atlases use <see cref="UvSpace.Image"/>; screens use <see cref="UvSpace.Bottom"/>.</summary>
    public UvSpace UvSpace { get; init; } = UvSpace.Bottom;

    /// <summary>Generate mipmaps for this texture. Disable for packed atlases so neighbouring tiles do not bleed.</summary>
    public bool Mipmaps { get; init; } = true;

    /// <summary>Lighting response for textured parts.</summary>
    public SurfaceKind Surface { get; init; } = SurfaceKind.Lit;
}
