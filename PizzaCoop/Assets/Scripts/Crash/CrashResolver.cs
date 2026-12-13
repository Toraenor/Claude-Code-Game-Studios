using UnityEngine;

/// <summary>
/// The parts of crash handling the route and the city share: the truck as a crash body, what an impulse does to
/// the truck, and cars bumping cars. Moved out of <see cref="RouteBuilder"/> for story 007 unchanged.
/// </summary>
public static class CrashResolver
{
    /// <summary>The truck as a crash body at a position and velocity (x, z), with the hit box (width, length).</summary>
    public static CrashBody TruckBody(CrashTuning crash, Vector2 size, Vector2 position, Vector2 velocity) =>
        new CrashBody(position, velocity, crash.truckMass, crash.Inertia(crash.truckMass, size));

    /// <summary>
    /// Overlap of the truck's oriented hit box with an axis-aligned rectangle (separating axis test on the four
    /// box axes). <paramref name="normal"/> points from the truck to the rectangle along the axis of least
    /// overlap, <paramref name="overlap"/> is how far to push the truck back along it, and <paramref name="reach"/>
    /// is how far the truck's box extends from its centre along the normal. The box only counts where the truck
    /// really is, so a truck driving at an angle does not hit things before it touches them.
    /// </summary>
    /// <param name="center">Middle of the truck's hit box (x, z).</param>
    /// <param name="heading">Truck heading in radians, clockwise from +Z.</param>
    /// <param name="size">Hit box (width, length) in metres.</param>
    public static bool OverlapTruck(Vector2 center, float heading, Vector2 size, Rect solid, out Vector2 normal, out float overlap, out float reach)
    {
        Vector2 forward = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
        Vector2 right = new Vector2(forward.y, -forward.x);
        Vector2 half = size / 2f, solidHalf = solid.size / 2f;
        Vector2 delta = solid.center - center;
        normal = Vector2.zero;
        overlap = float.MaxValue;
        reach = 0f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 axis = i == 0 ? Vector2.right : i == 1 ? Vector2.up : i == 2 ? forward : right;
            float truckRadius = half.x * Mathf.Abs(Vector2.Dot(right, axis)) + half.y * Mathf.Abs(Vector2.Dot(forward, axis));
            float solidRadius = solidHalf.x * Mathf.Abs(axis.x) + solidHalf.y * Mathf.Abs(axis.y);
            float distance = Vector2.Dot(delta, axis);
            float depth = truckRadius + solidRadius - Mathf.Abs(distance);
            if (depth <= 0f) return false;
            if (depth < overlap)
            {
                overlap = depth;
                normal = distance >= 0f ? axis : -axis;
                reach = truckRadius;
            }
        }
        return true;
    }

    /// <summary>Gives the truck what the impulse did to it; a crash gets its severity and may launch it.</summary>
    public static void HitTruck(TruckController truck, CrashTuning crash, CrashResult result, Vector2 contact, bool isCrash, float closing, float launchMinClosing)
    {
        truck.ApplyImpulse(new TruckHit
        {
            DeltaVelocity = new Vector3(result.DeltaVelocityA.x, 0f, result.DeltaVelocityA.y),
            Spin = result.SpinA,
            IsCrash = isCrash,
            Severity = isCrash ? crash.Severity(result.DeltaVelocityA.magnitude) : 0f,
            Point = new Vector3(contact.x, truck.Position.y, contact.y),
            LaunchSpeed = isCrash ? crash.LaunchSpeed(closing, launchMinClosing) : 0f,
        });
    }

    /// <summary>
    /// A knocked car that runs into another car bumps it: both get an impulse and the other may be knocked in turn.
    /// Each bump loses energy (restitution below 1), has a cooldown and speeds are capped, so a chain dies out.
    /// </summary>
    public static void CollideCars(CrashTuning c, TrafficCar a, TrafficCar b)
    {
        if (!a.Knocked && !b.Knocked) return;
        Vector2 positionA = a.WorldPosition, positionB = b.WorldPosition;
        Vector2 halfA = a.HitBox / 2f, halfB = b.HitBox / 2f;
        Vector2 gap = halfA + halfB - new Vector2(Mathf.Abs(positionA.x - positionB.x), Mathf.Abs(positionA.y - positionB.y));
        if (gap.x <= 0f || gap.y <= 0f) return;

        bool alongRoad = gap.y < gap.x;
        Vector2 normal = alongRoad
            ? new Vector2(0f, positionA.y < positionB.y ? 1f : -1f)
            : new Vector2(positionA.x < positionB.x ? 1f : -1f, 0f);
        float overlap = alongRoad ? gap.y : gap.x;
        float massA = c.Mass(a.Kind), massB = c.Mass(b.Kind);
        a.Nudge(-normal * overlap * (massB / (massA + massB)));
        b.Nudge(normal * overlap * (massA / (massA + massB)));

        Vector2 velocityA = a.WorldVelocity, velocityB = b.WorldVelocity;
        float closing = Vector2.Dot(velocityA - velocityB, normal);
        if (closing <= c.carBumpMinSpeed || a.BumpCooldownLeft > 0f || b.BumpCooldownLeft > 0f) return;

        Vector2 contact = (Vector2.Max(positionA - halfA, positionB - halfB) + Vector2.Min(positionA + halfA, positionB + halfB)) / 2f;
        CrashResult result = CrashImpulse.Resolve(
            new CrashBody(positionA, velocityA, massA, c.Inertia(massA, a.HitBox)),
            new CrashBody(positionB, velocityB, massB, c.Inertia(massB, b.HitBox)),
            contact, normal, c.restitution, c.friction, c.spinScale);
        a.Knock(result.DeltaVelocityA, result.SpinA);
        b.Knock(result.DeltaVelocityB, result.SpinB);
        a.BumpCooldownLeft = c.carBumpCooldown;
        b.BumpCooldownLeft = c.carBumpCooldown;
    }
}
