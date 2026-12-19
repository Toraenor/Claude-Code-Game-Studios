using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An open way through waypoints that a car drives once, from the first point to the last (story 034: the rival vans).
/// It is the <see cref="ICarRail"/> of its car: s is the distance from the first point, held between 0 and
/// <see cref="Length"/>; the offset is to the right of the direction of travel. Unlike <see cref="CityLoop"/> it does not wrap.
/// </summary>
public class CityPath : ICarRail
{
    private readonly Vector2[] _points;
    private readonly float[] _distance;   // distance from point 0 to point i

    /// <summary>A way through the points in order; points too close to the one before are skipped. Needs two distinct points.</summary>
    public CityPath(IList<Vector2> points)
    {
        List<Vector2> kept = new List<Vector2>();
        foreach (Vector2 p in points)
            if (kept.Count == 0 || (kept[kept.Count - 1] - p).sqrMagnitude > 0.0001f) kept.Add(p);
        if (kept.Count < 2) kept.Add(kept.Count == 0 ? Vector2.up : kept[0] + Vector2.up);   // never a way of length 0
        _points = kept.ToArray();
        _distance = new float[_points.Length];
        for (int i = 1; i < _points.Length; i++) _distance[i] = _distance[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
    }

    /// <summary>Length of the way in metres.</summary>
    public float Length => _distance[_points.Length - 1];

    /// <summary>The last point.</summary>
    public Vector2 End => _points[_points.Length - 1];

    /// <inheritdoc/>
    public Vector2 ToWorld(float s, float offset)
    {
        int i = SegmentAt(s, out float local);
        Vector2 direction = (_points[i + 1] - _points[i]).normalized;
        return _points[i] + direction * local + new Vector2(direction.y, -direction.x) * offset;
    }

    /// <inheritdoc/>
    public void ToRail(Vector2 world, out float s, out float offset)
    {
        float best = float.MaxValue;
        s = 0f;
        offset = 0f;
        for (int i = 0; i < _points.Length - 1; i++)
        {
            Vector2 a = _points[i], ab = _points[i + 1] - a;
            float length = ab.magnitude;
            float along = Mathf.Clamp(Vector2.Dot(world - a, ab) / length, 0f, length);
            Vector2 closest = a + ab / length * along;
            float distance = (world - closest).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            s = _distance[i] + along;
            offset = Vector2.Dot(world - closest, new Vector2(ab.y, -ab.x) / length);
        }
    }

    /// <inheritdoc/>
    public Vector2 Direction(float s)
    {
        int i = SegmentAt(s, out _);
        return (_points[i + 1] - _points[i]).normalized;
    }

    /// <inheritdoc/>
    public float HitBoxYaw(float s)
    {
        Vector2 direction = Direction(s);
        return Mathf.Atan2(direction.x, direction.y);
    }

    /// <inheritdoc/>
    public float LaneOffset(int lane) => 0f;

    /// <inheritdoc/>
    public int NearestLane(float offset) => 0;

    // The segment s falls on (s held to the way) and the distance into it
    private int SegmentAt(float s, out float local)
    {
        float held = Mathf.Clamp(s, 0f, Length);
        int i = 0;
        while (i < _points.Length - 2 && _distance[i + 1] <= held) i++;
        local = held - _distance[i];
        return i;
    }
}
