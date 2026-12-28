using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Soft-edged world-space box of indirect irradiance, in linear RGB.</summary>
public sealed record AmbientVolume(Vector3 Center, Vector3 Half, Vector3 Irradiance);
