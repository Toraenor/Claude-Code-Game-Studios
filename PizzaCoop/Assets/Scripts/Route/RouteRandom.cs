/// <summary>
/// Small seeded random generator (mulberry32, the one of the reference build), so the same
/// seed always gives the same route. Story-002. Use only through a field or a local, never a copy.
/// </summary>
public struct RouteRandom
{
    private uint _state;

    /// <summary>Starts the sequence from a seed.</summary>
    public RouteRandom(int seed) { _state = unchecked((uint)seed); }

    /// <summary>Next value in [0, 1).</summary>
    public float Next()
    {
        unchecked
        {
            _state += 0x6D2B79F5u;
            uint t = (_state ^ (_state >> 15)) * (_state | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (float)((t ^ (t >> 14)) / 4294967296.0);
        }
    }

    /// <summary>Next value in [min, max).</summary>
    public float Range(float min, float max) => min + (max - min) * Next();

    /// <summary>Next whole number in [0, count).</summary>
    public int Index(int count) => (int)(Next() * count);
}
