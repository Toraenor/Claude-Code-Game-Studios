using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A closed ring of waypoints along a street that traffic cars drive round (story-007): out along one lane,
/// round the end and back along the other. It is the <see cref="ICarRail"/> of its cars: s is the distance
/// along the ring (it wraps), the offset is to the right of the direction of travel.
/// </summary>
public class CityLoop : ICarRail
{
    private readonly Vector2[] _points;
    private readonly float[] _distance;   // distance from point 0 to point i; the last entry is the whole ring

    /// <summary>Creates a ring through the points in order, closing from the last back to the first.</summary>
    public CityLoop(IList<Vector2> points)
    {
        _points = new Vector2[points.Count];
        _distance = new float[points.Count + 1];
        for (int i = 0; i < _points.Length; i++)
        {
            _points[i] = points[i];
            if (i > 0) _distance[i] = _distance[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
        }
        _distance[_points.Length] = _distance[_points.Length - 1] + Vector2.Distance(_points[_points.Length - 1], _points[0]);
    }

    /// <summary>Length of the whole ring in metres.</summary>
    public float Length => _distance[_points.Length];

    /// <inheritdoc/>
    public Vector2 ToWorld(float s, float offset)
    {
        int i = SegmentAt(s, out float local);
        Vector2 a = _points[i], b = Next(i);
        Vector2 direction = (b - a).normalized;
        return a + direction * local + new Vector2(direction.y, -direction.x) * offset;
    }

    /// <inheritdoc/>
    public void ToRail(Vector2 world, out float s, out float offset)
    {
        float best = float.MaxValue;
        s = 0f;
        offset = 0f;
        for (int i = 0; i < _points.Length; i++)
        {
            Vector2 a = _points[i], ab = Next(i) - a;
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
        return (Next(i) - _points[i]).normalized;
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

    private Vector2 Next(int i) => _points[(i + 1) % _points.Length];

    // The segment s falls on (s wraps round the ring) and the distance into it
    private int SegmentAt(float s, out float local)
    {
        float wrapped = s - Mathf.Floor(s / Length) * Length;
        int i = 0;
        while (i < _points.Length - 1 && _distance[i + 1] <= wrapped) i++;
        local = wrapped - _distance[i];
        return i;
    }
}
