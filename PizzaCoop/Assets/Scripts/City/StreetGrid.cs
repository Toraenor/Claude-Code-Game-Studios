using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The city's streets as a grid of centre lines (story 034), for routes that follow the streets: the rival vans drive them.
/// Streets along z stand at x = <see cref="Centre"/>(i) for i in 0..blocksX, streets along x at z = Centre(j) for j in
/// 0..blocksZ, and every street runs from the first crossing to the last. Pure maths, so it is unit-testable.
/// </summary>
public class StreetGrid
{
    private readonly int _countX, _countZ;   // streets along z (fixed x), streets along x (fixed z)
    private readonly float _pitch, _half;

    /// <summary>A grid of <paramref name="blocksX"/> by <paramref name="blocksZ"/> blocks, one street every <paramref name="pitch"/> metres.</summary>
    public StreetGrid(int blocksX, int blocksZ, float pitch, float streetWidth)
    {
        _countX = blocksX + 1;
        _countZ = blocksZ + 1;
        _pitch = pitch;
        _half = streetWidth / 2f;
    }

    /// <summary>The grid of a city's tuning.</summary>
    public StreetGrid(CityTuning city) : this(city.blocksX, city.blocksZ, city.Pitch, city.streetWidth) { }

    /// <summary>The centre line of street <paramref name="i"/> (the same formula as <see cref="CityLayout.StreetCenter"/>).</summary>
    public float Centre(int i) => i * _pitch + _half;

    /// <summary>Number of crossings.</summary>
    public int NodeCount => _countX * _countZ;

    /// <summary>Where crossing <paramref name="node"/> is.</summary>
    public Vector2 Node(int node) => new Vector2(Centre(node % _countX), Centre(node / _countX));

    /// <summary>
    /// The nearest point on a street's centre line. <paramref name="alongZ"/> is true when it is on a street along z
    /// (a fixed x), and <paramref name="street"/> is that street's index.
    /// </summary>
    public Vector2 Snap(Vector2 p, out bool alongZ, out int street)
    {
        int ix = Mathf.Clamp(Mathf.RoundToInt((p.x - _half) / _pitch), 0, _countX - 1);
        int iz = Mathf.Clamp(Mathf.RoundToInt((p.y - _half) / _pitch), 0, _countZ - 1);
        Vector2 onX = new Vector2(Centre(ix), Mathf.Clamp(p.y, Centre(0), Centre(_countZ - 1)));   // on the street along z
        Vector2 onZ = new Vector2(Mathf.Clamp(p.x, Centre(0), Centre(_countX - 1)), Centre(iz));   // on the street along x
        alongZ = (p - onX).sqrMagnitude <= (p - onZ).sqrMagnitude;
        street = alongZ ? ix : iz;
        return alongZ ? onX : onZ;
    }

    /// <summary>
    /// The shortest way along the streets from <paramref name="from"/> to <paramref name="to"/>, both first moved onto the
    /// nearest centre line: the start, the crossings to turn at, the end. Never two equal points in a row.
    /// </summary>
    public List<Vector2> Route(Vector2 from, Vector2 to)
    {
        Vector2 a = Snap(from, out bool aZ, out int aStreet);
        Vector2 b = Snap(to, out bool bZ, out int bStreet);
        float[] fromA = Distances(a, aZ, aStreet, out int[] previous);

        // Straight along the street when both lie on it; otherwise in by the best crossing next to the end
        float best = aZ == bZ && aStreet == bStreet ? Vector2.Distance(a, b) : float.PositiveInfinity;
        int last = -1;
        foreach (int node in Ends(b, bZ, bStreet))
        {
            float d = fromA[node] + Vector2.Distance(Node(node), b);
            if (d < best - 0.001f) { best = d; last = node; }
        }
        List<Vector2> points = new List<Vector2> { a };
        if (last >= 0)
        {
            List<Vector2> turns = new List<Vector2>();
            for (int node = last; node >= 0; node = previous[node]) turns.Add(Node(node));
            turns.Reverse();
            foreach (Vector2 turn in turns) AddPoint(points, turn);
        }
        AddPoint(points, b);
        return points;
    }

    /// <summary>Length in metres of a way through these points.</summary>
    public static float Length(IReadOnlyList<Vector2> points)
    {
        float length = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
        return length;
    }

    /// <summary>
    /// How far each crossing is from <paramref name="p"/> along the streets (p first moved onto the nearest centre line),
    /// indexed by crossing.
    /// </summary>
    public float[] DistancesFrom(Vector2 p)
    {
        Vector2 a = Snap(p, out bool alongZ, out int street);
        return Distances(a, alongZ, street, out _);
    }

    /// <summary>
    /// The same way moved sideways by <paramref name="offset"/> metres to the right of the direction of travel, keeping
    /// each corner where the two moved lines meet: a lane to drive in.
    /// </summary>
    public static List<Vector2> OffsetRight(IReadOnlyList<Vector2> points, float offset)
    {
        List<Vector2> moved = new List<Vector2>(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 rIn = i > 0 ? Right(points[i] - points[i - 1]) : Vector2.zero;
            Vector2 rOut = i < points.Count - 1 ? Right(points[i + 1] - points[i]) : Vector2.zero;
            if (rIn == Vector2.zero) rIn = rOut;
            if (rOut == Vector2.zero) rOut = rIn;
            float meet = 1f + Vector2.Dot(rIn, rOut);   // 2 straight on, 1 at a right-angle turn
            moved.Add(points[i] + (meet > 0.1f ? (rIn + rOut) * offset / meet : rIn * offset));
        }
        return moved;
    }

    /// <summary>
    /// The point <paramref name="metres"/> further on past the end of a way, in its last direction, kept on the street
    /// (never past its last crossing).
    /// </summary>
    public Vector2 BeyondEnd(IReadOnlyList<Vector2> points, float metres)
    {
        Vector2 end = points[points.Count - 1];
        if (points.Count < 2) return end;
        Vector2 direction = (end - points[points.Count - 2]).normalized;
        Vector2 far = end + direction * metres;
        return new Vector2(Mathf.Clamp(far.x, Centre(0), Centre(_countX - 1)), Mathf.Clamp(far.y, Centre(0), Centre(_countZ - 1)));
    }

    /// <summary>
    /// A point on a street moved <paramref name="metres"/> along it (towards higher x or z when positive), kept between its
    /// first and last crossing; <paramref name="fits"/> is false when it had to be held back.
    /// </summary>
    public Vector2 MoveAlong(Vector2 onStreet, bool alongZ, float metres, out bool fits)
    {
        float lo = Centre(0), hi = Centre((alongZ ? _countZ : _countX) - 1);
        float along = (alongZ ? onStreet.y : onStreet.x) + metres;
        fits = along >= lo && along <= hi;
        along = Mathf.Clamp(along, lo, hi);
        return alongZ ? new Vector2(onStreet.x, along) : new Vector2(along, onStreet.y);
    }

    private static Vector2 Right(Vector2 d)
    {
        float length = d.magnitude;
        return length < 0.001f ? Vector2.zero : new Vector2(d.y, -d.x) / length;
    }

    private static void AddPoint(List<Vector2> points, Vector2 p)
    {
        if ((points[points.Count - 1] - p).sqrMagnitude > 0.0001f) points.Add(p);
    }

    private int NodeAt(int ix, int iz) => iz * _countX + ix;

    // The crossings at each end of the stretch of street a point lies on (one when it is on a crossing)
    private IEnumerable<int> Ends(Vector2 p, bool alongZ, int street)
    {
        int count = alongZ ? _countZ : _countX;
        float along = alongZ ? p.y : p.x;
        int lo = Mathf.Clamp(Mathf.FloorToInt((along - _half) / _pitch), 0, count - 1);
        int hi = Mathf.Min(lo + 1, count - 1);
        yield return alongZ ? NodeAt(street, lo) : NodeAt(lo, street);
        if (hi != lo) yield return alongZ ? NodeAt(street, hi) : NodeAt(hi, street);
    }

    // Dijkstra from a point on a street to every crossing; previous[] gives the way back (-1 at the first crossing)
    private float[] Distances(Vector2 a, bool alongZ, int street, out int[] previous)
    {
        int n = NodeCount;
        float[] distance = new float[n];
        previous = new int[n];
        bool[] done = new bool[n];
        for (int i = 0; i < n; i++) { distance[i] = float.PositiveInfinity; previous[i] = -1; }
        foreach (int node in Ends(a, alongZ, street)) distance[node] = Vector2.Distance(a, Node(node));
        for (int step = 0; step < n; step++)
        {
            int u = -1;
            for (int i = 0; i < n; i++)
                if (!done[i] && (u < 0 || distance[i] < distance[u])) u = i;
            if (u < 0 || float.IsPositiveInfinity(distance[u])) break;
            done[u] = true;
            int ux = u % _countX, uz = u / _countX;
            Relax(u, ux - 1, uz, distance, previous);
            Relax(u, ux + 1, uz, distance, previous);
            Relax(u, ux, uz - 1, distance, previous);
            Relax(u, ux, uz + 1, distance, previous);
        }
        return distance;
    }

    private void Relax(int u, int vx, int vz, float[] distance, int[] previous)
    {
        if (vx < 0 || vz < 0 || vx >= _countX || vz >= _countZ) return;
        int v = NodeAt(vx, vz);
        float d = distance[u] + _pitch;
        if (d >= distance[v]) return;
        distance[v] = d;
        previous[v] = u;
    }
}
