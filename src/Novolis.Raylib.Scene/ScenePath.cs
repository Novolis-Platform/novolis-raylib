using System.Numerics;

namespace Novolis.Raylib.Scene;

/// <summary>Polyline sampled by distance. Used by walks, flybys, and eye paths.</summary>
public sealed class ScenePath
{
    readonly Vector3[] points;
    readonly float[] distances;

    /// <summary>Builds a path from two or more world points.</summary>
    public ScenePath(IReadOnlyList<Vector3> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2)
            throw new ArgumentException("A path needs at least two points.", nameof(points));
        this.points = [.. points];
        distances = new float[this.points.Length];
        for (int i = 1; i < this.points.Length; i++)
            distances[i] = distances[i - 1] + Vector3.Distance(this.points[i - 1], this.points[i]);
        if (distances[^1] <= 1e-5f)
            throw new ArgumentException("A path needs a positive length.", nameof(points));
    }

    /// <summary>Total polyline length in metres.</summary>
    public float Length => distances[^1];

    /// <summary>Point at <paramref name="distance"/> metres from the start, clamped to the path.</summary>
    public Vector3 AtDistance(float distance)
    {
        distance = Math.Clamp(distance, 0, Length);
        int i = Segment(distance);
        float span = distances[i + 1] - distances[i];
        float t = span <= 1e-6f ? 0 : (distance - distances[i]) / span;
        return Vector3.Lerp(points[i], points[i + 1], t);
    }

    /// <summary>Unit tangent at <paramref name="distance"/> metres from the start.</summary>
    public Vector3 Tangent(float distance)
    {
        int i = Segment(Math.Clamp(distance, 0, Length));
        var delta = points[i + 1] - points[i];
        return delta.LengthSquared() < 1e-10f ? Vector3.UnitZ : Vector3.Normalize(delta);
    }

    int Segment(float distance)
    {
        for (int i = 0; i < distances.Length - 1; i++)
        {
            if (distance <= distances[i + 1] || i == distances.Length - 2)
                return i;
        }

        return distances.Length - 2;
    }
}
