namespace Novolis.Raylib.Scene;

/// <summary>Renderer-neutral scene: parts, lamps, and optional ambient volumes.</summary>
public sealed class SceneDocument
{
    /// <summary>Meshes to upload.</summary>
    public required IReadOnlyList<ScenePart> Parts { get; init; }

    /// <summary>Area lamps. Empty is allowed; interiors then rely on ambient and bounce.</summary>
    public IReadOnlyList<SceneLight> Lights { get; init; } = [];

    /// <summary>Optional interior bounce boxes. At most 16.</summary>
    public IReadOnlyList<AmbientVolume> Volumes { get; init; } = [];

    /// <summary>Throws when any part or volume is invalid.</summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Parts);
        if (Volumes.Count > 16)
            throw new ArgumentOutOfRangeException(nameof(Volumes), "At most 16 ambient volumes are supported.");
        foreach (var part in Parts)
            part.Validate();
        foreach (var light in Lights)
        {
            if (light.Watts < 0)
                throw new ArgumentOutOfRangeException(nameof(Lights), "Lamp power cannot be negative.");
        }
    }
}
