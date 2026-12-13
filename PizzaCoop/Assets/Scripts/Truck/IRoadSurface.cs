using UnityEngine;

/// <summary>What the ground is made of at a point.</summary>
public enum SurfaceKind
{
    /// <summary>Road: full speed.</summary>
    Asphalt,
    /// <summary>Sidewalk, shoulder or gravel: the truck is slowed.</summary>
    Sidewalk,
    /// <summary>Grass or a ditch: the truck is slowed.</summary>
    Park,
    /// <summary>A building or wall: solid.</summary>
    Building,
}

/// <summary>
/// What the truck needs to know about the ground it drives on, for any point of the plane (no centre line
/// is assumed). Positions are (x, z) in world metres. The straight route (<see cref="StraightRoadSurface"/>,
/// <see cref="RouteBuilder"/>) answers through its centre line; the city (story 007) answers from its street grid.
/// </summary>
public interface IRoadSurface
{
    /// <summary>
    /// What the ground is at a point. <paramref name="edgeMargin"/> is how far inside the asphalt edge a point
    /// must be to count as asphalt (the truck's wheels, not its centre, are what leave the road).
    /// </summary>
    SurfaceKind KindAt(Vector2 position, float edgeMargin);

    /// <summary>Height of the driving surface at a point in metres (0 on flat ground, above 0 on a ramp).</summary>
    float HeightAt(Vector2 position);

    /// <summary>Multiplier of the truck's off-road top speed on this kind of ground (1 = like the old gravel). Only used off the asphalt.</summary>
    float OffroadSpeedScale(SurfaceKind kind);

    /// <summary>
    /// True when the road holds the truck's heading near its own (the straight route): <paramref name="heading"/>
    /// is the road heading in radians, clockwise from +Z. False on a free surface such as the city.
    /// </summary>
    bool TryGetGuideHeading(Vector2 position, out float heading);

    /// <summary>The nearest point on the road to a position, and the road heading there (radians, clockwise from +Z): where a reset puts the truck.</summary>
    void NearestRoad(Vector2 position, out Vector2 point, out float heading);
}
