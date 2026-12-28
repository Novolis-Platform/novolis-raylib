namespace Novolis.Raylib.Scene;

/// <summary>How a textured surface combines with lighting.</summary>
public enum SurfaceKind
{
    /// <summary>Ordinary lit material. Texture alpha is unused.</summary>
    Lit,

    /// <summary>Texture colour replaces the base colour by texture alpha.</summary>
    Decal,

    /// <summary>Emissive display with suppressed glare.</summary>
    AntiGlareDisplay,
}
