using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>
/// Human eye camera: walk a path with gait, or stand and swivel the head.
/// Combine both by walking and adding <see cref="LookAt"/> cues.
/// </summary>
public sealed class VirtualEyes : ISceneMove
{
    readonly ScenePath? path;
    readonly Vector3 standEye;
    readonly float eyeHeight;
    readonly float speed;
    readonly float lensMm;
    readonly List<LookCue> looks = [];
    readonly bool alongPath;

    VirtualEyes(ScenePath? path, Vector3 standEye, float eyeHeight, float speed, float lensMm, bool alongPath)
    {
        this.path = path;
        this.standEye = standEye;
        this.eyeHeight = eyeHeight;
        this.speed = speed;
        this.lensMm = lensMm;
        this.alongPath = alongPath;
    }

    /// <summary>Standing or seated eyes at a fixed world point, looking along +Z until a look cue.</summary>
    public static VirtualEyes Stand(Vector3 eye, float lensMm = 28) =>
        new(null, eye, 0, 0, lensMm, alongPath: false);

    /// <summary>Walk a floor polyline. Points are feet positions; eyes sit <paramref name="eyeHeight"/> above them.</summary>
    public static VirtualEyes Walk(IReadOnlyList<Vector3> feetPath, float eyeHeight = 1.65f, float speed = 1.25f, float lensMm = 28)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eyeHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
        return new VirtualEyes(new ScenePath(feetPath), default, eyeHeight, speed, lensMm, alongPath: true);
    }

    /// <summary>Turn the head toward <paramref name="target"/>, then hold.</summary>
    public VirtualEyes LookAt(Vector3 target, float dwellSeconds = 1.2f, float turnSeconds = 0.7f)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dwellSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turnSeconds);
        looks.Add(new LookCue(target, turnSeconds, dwellSeconds));
        return this;
    }

    /// <inheritdoc />
    public float DurationSeconds
    {
        get
        {
            float lookTime = looks.Sum(cue => cue.TurnSeconds + cue.DwellSeconds);
            if (path is null)
                return Math.Max(lookTime, 0.5f);
            return Math.Max(path.Length / speed, lookTime);
        }
    }

    /// <inheritdoc />
    public SceneCamera At(float seconds)
    {
        seconds = Math.Max(0, seconds);
        var (eye, heading) = Pose(seconds);
        var look = LookDirection(seconds, eye, heading);
        var target = eye + look;
        var up = Vector3.UnitY;
        if (MathF.Abs(Vector3.Dot(look, up)) > 0.98f)
            up = Vector3.UnitZ;
        return new SceneCamera("eyes", eye, target, up, lensMm);
    }

    (Vector3 Eye, Vector3 Heading) Pose(float seconds)
    {
        if (path is null)
            return (standEye, Vector3.UnitZ);

        float distance = Math.Min(path.Length, seconds * speed);
        var heading = FloorHeading(path.Tangent(distance));
        return (GaitEye(path.AtDistance(distance), heading, distance), heading);
    }

    static Vector3 FloorHeading(Vector3 tangent)
    {
        tangent.Y = 0;
        return tangent.LengthSquared() < 1e-8f ? Vector3.UnitZ : Vector3.Normalize(tangent);
    }

    Vector3 GaitEye(Vector3 feet, Vector3 heading, float distance)
    {
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, heading));
        float phase = distance / 0.75f * MathF.Tau;
        float bob = 0.022f * MathF.Sin(phase);
        float sway = 0.012f * MathF.Sin(phase * 0.5f);
        return feet + Vector3.UnitY * (eyeHeight + bob) + right * sway;
    }

    Vector3 LookDirection(float seconds, Vector3 eye, Vector3 heading)
    {
        var rest = alongPath ? RestLook(heading) : heading;
        if (looks.Count == 0)
            return rest;

        float t = 0;
        var previous = rest;
        foreach (var cue in looks)
        {
            var desired = Direction(eye, cue.Target);
            if (seconds <= t + cue.TurnSeconds)
            {
                float u = cue.TurnSeconds <= 0 ? 1 : Math.Clamp((seconds - t) / cue.TurnSeconds, 0, 1);
                u = u * u * (3 - 2 * u);
                return Vector3.Normalize(Vector3.Lerp(previous, desired, u));
            }

            t += cue.TurnSeconds;
            if (seconds <= t + cue.DwellSeconds)
                return desired;
            t += cue.DwellSeconds;
            previous = desired;
        }

        return previous;
    }

    static Vector3 RestLook(Vector3 heading)
    {
        var look = heading + new Vector3(0, -0.12f, 0);
        return look.LengthSquared() < 1e-8f ? heading : Vector3.Normalize(look);
    }

    static Vector3 Direction(Vector3 eye, Vector3 target)
    {
        var delta = target - eye;
        return delta.LengthSquared() < 1e-8f ? Vector3.UnitZ : Vector3.Normalize(delta);
    }
}
