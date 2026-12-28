using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>World-space area lamp used for shadows and direct lighting.</summary>
public sealed record SceneLight(Vector3 Eye, Vector3 Target, float Watts, Vector3 Tint)
{
    /// <summary>White lamp with the given power.</summary>
    public SceneLight(Vector3 eye, Vector3 target, float watts)
        : this(eye, target, watts, Vector3.One)
    {
    }
}
