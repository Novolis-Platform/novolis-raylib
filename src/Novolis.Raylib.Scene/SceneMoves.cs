using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Ready-made camera moves for orbit, flyby, walk, and hold shots.</summary>
public static class SceneMoves
{
    /// <summary>Circle around <paramref name="target"/>. <paramref name="height"/> is the camera world Y.</summary>
    public static ISceneMove Orbit(
        Vector3 target,
        float radius,
        float height,
        float seconds = 8,
        float startDegrees = 0,
        float sweepDegrees = 360,
        float lensMm = 35)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(radius);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        return new OrbitMove(target, radius, height, seconds, startDegrees, sweepDegrees, lensMm);
    }

    /// <summary>Straight flight from <paramref name="from"/> to <paramref name="to"/>, looking at <paramref name="lookAt"/>.</summary>
    public static ISceneMove Flyby(Vector3 from, Vector3 to, Vector3 lookAt, float seconds = 6, float lensMm = 35)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        return new FlybyMove(from, to, lookAt, seconds, lensMm);
    }

    /// <summary>Eye-height walk along a floor path, looking along the direction of travel.</summary>
    public static ISceneMove Walk(
        IReadOnlyList<Vector3> path,
        float eyeHeight = 1.65f,
        float speed = 1.35f,
        float lensMm = 28)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eyeHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
        return VirtualEyes.Walk(path, eyeHeight, speed, lensMm);
    }

    /// <summary>Hold one camera for a duration.</summary>
    public static ISceneMove Hold(SceneCamera camera, float seconds)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        return new HoldMove(camera, seconds);
    }

    sealed class OrbitMove(Vector3 target, float radius, float height, float seconds, float startDegrees, float sweepDegrees, float lensMm) : ISceneMove
    {
        public float DurationSeconds => seconds;

        public SceneCamera At(float time)
        {
            float u = seconds <= 0 ? 0 : Math.Clamp(time / seconds, 0, 1);
            float radians = (startDegrees + sweepDegrees * u) * MathF.PI / 180f;
            var eye = new Vector3(target.X + MathF.Sin(radians) * radius, height, target.Z + MathF.Cos(radians) * radius);
            return new SceneCamera("orbit", eye, target, Vector3.UnitY, lensMm);
        }
    }

    sealed class FlybyMove(Vector3 from, Vector3 to, Vector3 lookAt, float seconds, float lensMm) : ISceneMove
    {
        public float DurationSeconds => seconds;

        public SceneCamera At(float time)
        {
            float u = seconds <= 0 ? 0 : Math.Clamp(time / seconds, 0, 1);
            u = u * u * (3 - 2 * u);
            return new SceneCamera("flyby", Vector3.Lerp(from, to, u), lookAt, Vector3.UnitY, lensMm);
        }
    }

    sealed class HoldMove(SceneCamera camera, float seconds) : ISceneMove
    {
        public float DurationSeconds => seconds;

        public SceneCamera At(float time) => camera;
    }
}
