using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Named camera for stills and video. Lens length uses the CAD 18 mm film-back convention.</summary>
public sealed record SceneCamera(string Name, Vector3 Eye, Vector3 Target, Vector3 Up, float LensMm)
{
    /// <summary>Perspective camera looking at <paramref name="target"/> with world +Y up and a 35 mm lens.</summary>
    public SceneCamera(string name, Vector3 eye, Vector3 target)
        : this(name, eye, target, Vector3.UnitY, 35f)
    {
    }

    /// <summary>Builds a camera whose vertical field of view matches <paramref name="fovYDegrees"/> at the given aspect.</summary>
    public static SceneCamera FromFovY(string name, Vector3 eye, Vector3 target, float fovYDegrees, float aspect, Vector3? up = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fovYDegrees);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
        var lensY = 1f / MathF.Tan(fovYDegrees * MathF.PI / 360f);
        var lensMm = lensY * 18f / aspect;
        return new SceneCamera(name, eye, target, up ?? Vector3.UnitY, lensMm);
    }
}
