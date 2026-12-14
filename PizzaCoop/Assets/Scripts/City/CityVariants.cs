using UnityEngine;

/// <summary>
/// Picks which look (variant) of a prop an object wears, from the seed and the object's position, never from the layout's
/// random stream: taking extra draws from that stream would change the street grid, the buildings and the delivery spots.
/// The same seed and position always give the same variant. Story-011 (design/game-brief.md, MVP feature 4).
/// </summary>
public static class CityVariants
{
    /// <summary>A variant index in [0, count) for a position. <paramref name="salt"/> keeps the picks of different kinds of prop apart.</summary>
    public static int Pick(int seed, Vector2 position, int salt, int count)
    {
        if (count <= 1) return 0;
        unchecked
        {
            uint h = (uint)seed * 2654435761u;
            h ^= (uint)Mathf.RoundToInt(position.x * 100f) * 0x85EBCA6Bu;
            h = (h << 13) | (h >> 19);
            h ^= (uint)Mathf.RoundToInt(position.y * 100f) * 0xC2B2AE35u;
            h ^= (uint)salt * 0x27D4EB2Fu;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return (int)(h % (uint)count);
        }
    }

    /// <summary>Same, for a group of things that should look alike (a row of cones): the position is rounded to a square of this many metres.</summary>
    public static int PickCell(int seed, Vector2 position, float cell, int salt, int count) =>
        Pick(seed, new Vector2(Mathf.Floor(position.x / cell) * cell, Mathf.Floor(position.y / cell) * cell), salt, count);

    /// <summary>The element of a variant list picked for a position, or the fallback when the list is empty.</summary>
    public static T Choose<T>(T[] variants, T fallback, int seed, Vector2 position, int salt) where T : Object
    {
        if (variants == null || variants.Length == 0) return fallback;
        T pick = variants[Pick(seed, position, salt, variants.Length)];
        return pick != null ? pick : fallback;
    }
}
