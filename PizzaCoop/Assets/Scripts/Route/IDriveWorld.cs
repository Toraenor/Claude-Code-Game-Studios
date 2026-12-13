using UnityEngine;

/// <summary>
/// What hazards and traffic cars need from the place they are in, so the same hazards and cars work on the
/// straight route (<see cref="RouteBuilder"/>) and in the city (<see cref="CityBuilder"/>). Story-007.
/// Positions are (x, z) in world metres.
/// </summary>
public interface IDriveWorld
{
    /// <summary>Hazard, car and truck-box values (Assets/Data/RouteTuning.asset).</summary>
    RouteTuning Tuning { get; }

    /// <summary>The crash tuning (masses, impulse model, car tumbling).</summary>
    CrashTuning Crash { get; }

    /// <summary>The truck's speed as a share of its top speed, measured at the start of this step's interactions.</summary>
    float SpeedFraction { get; }

    /// <summary>Middle of the truck's hit box now.</summary>
    Vector2 TruckCenter { get; }

    /// <summary>Middle of the truck's hit box at the start of the last fixed step.</summary>
    Vector2 PreviousTruckCenter { get; }

    /// <summary>Next gameplay random value in [0, 1); seeded, so a run is repeatable.</summary>
    float Roll();

    /// <summary>
    /// Keeps a knocked car inside the world: pushes <paramref name="position"/> out of anything solid and bounces
    /// <paramref name="velocity"/> off it, keeping <paramref name="bounce"/> of the speed. <paramref name="hitBox"/> is the car's (width, length) turned to the world axes.
    /// </summary>
    void ConfineCar(ref Vector2 position, ref Vector2 velocity, Vector2 hitBox, float bounce);
}

/// <summary>
/// A line a traffic car follows: a position along it (<c>s</c>) and a sideways offset from it.
/// The route's rail is its centre line (s is the world z); the city's rails are closed loops of waypoints.
/// </summary>
public interface ICarRail
{
    /// <summary>World position of the point at s and offset.</summary>
    Vector2 ToWorld(float s, float offset);

    /// <summary>The s and offset of a world position (the nearest point of the rail).</summary>
    void ToRail(Vector2 world, out float s, out float offset);

    /// <summary>World displacement per unit of s at s (the route: (slope, 1); a loop: a unit vector).</summary>
    Vector2 Direction(float s);

    /// <summary>Angle in radians (clockwise from +Z) the car's hit box is turned by on the rail, before any spin of its own.</summary>
    float HitBoxYaw(float s);

    /// <summary>Sideways offset of a lane in metres.</summary>
    float LaneOffset(int lane);

    /// <summary>The lane whose offset is nearest to this one.</summary>
    int NearestLane(float offset);
}
