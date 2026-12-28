using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>One head turn toward a world point, then a dwell.</summary>
public sealed record LookCue(Vector3 Target, float TurnSeconds = 0.7f, float DwellSeconds = 1.2f);
