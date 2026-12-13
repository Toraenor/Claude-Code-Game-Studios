using UnityEngine;

/// <summary>
/// A vehicle (or a wall) in a crash, on the ground plane. Vectors are (x = world x, y = world z).
/// An infinite mass and inertia make an immovable body such as the fence.
/// </summary>
public struct CrashBody
{
    /// <summary>Centre of the body in metres.</summary>
    public Vector2 Position;
    /// <summary>Velocity in m/s.</summary>
    public Vector2 Velocity;
    /// <summary>Mass in kg; <see cref="float.PositiveInfinity"/> for an immovable body.</summary>
    public float Mass;
    /// <summary>Moment of inertia about the vertical axis in kg m^2; <see cref="float.PositiveInfinity"/> for an immovable body.</summary>
    public float Inertia;

    /// <summary>Creates a body.</summary>
    public CrashBody(Vector2 position, Vector2 velocity, float mass, float inertia)
    {
        Position = position;
        Velocity = velocity;
        Mass = mass;
        Inertia = inertia;
    }
}

/// <summary>What a crash does to both bodies: velocity changes and yaw spins (heading convention: positive turns right).</summary>
public struct CrashResult
{
    /// <summary>Velocity change of the first body in m/s.</summary>
    public Vector2 DeltaVelocityA;
    /// <summary>Velocity change of the second body in m/s.</summary>
    public Vector2 DeltaVelocityB;
    /// <summary>Yaw rate change of the first body in rad/s, positive = turns right (clockwise seen from above).</summary>
    public float SpinA;
    /// <summary>Yaw rate change of the second body in rad/s.</summary>
    public float SpinB;
    /// <summary>Normal impulse in N s (0 when the bodies were not closing).</summary>
    public float Impulse;
}

/// <summary>
/// Pure impulse maths of a crash between two bodies on the ground plane (rigid body with Coulomb friction),
/// so it can be tested without the game running. Implements story-006 (design/game-brief.md, MVP feature 4).
/// A hit through both centres gives velocity changes along the normal; the further the contact is from a
/// body's centre (across the impulse), the more that body spins. A heavier body changes its velocity less.
/// </summary>
public static class CrashImpulse
{
    /// <summary>
    /// Resolves one contact. Returns zeros when the bodies are not closing along the normal.
    /// </summary>
    /// <param name="a">The first body (the truck).</param>
    /// <param name="b">The second body (a car or the fence).</param>
    /// <param name="contact">Contact point in metres.</param>
    /// <param name="normal">Unit vector pointing from a to b at the contact.</param>
    /// <param name="restitution">Share of the closing speed that bounces back (0..1).</param>
    /// <param name="friction">Coulomb friction coefficient at the contact.</param>
    /// <param name="spinScale">Multiplier of the resulting spins (exaggeration).</param>
    public static CrashResult Resolve(CrashBody a, CrashBody b, Vector2 contact, Vector2 normal, float restitution, float friction, float spinScale)
    {
        Vector2 relative = a.Velocity - b.Velocity;
        float closing = Vector2.Dot(relative, normal);
        if (closing <= 0f) return default;

        float invMassA = 1f / a.Mass, invMassB = 1f / b.Mass;
        float invInertiaA = 1f / a.Inertia, invInertiaB = 1f / b.Inertia;
        Vector2 armA = contact - a.Position, armB = contact - b.Position;

        float crossA = Cross(armA, normal), crossB = Cross(armB, normal);
        float normalMass = invMassA + invMassB + crossA * crossA * invInertiaA + crossB * crossB * invInertiaB;
        float j = (1f + restitution) * closing / normalMass;

        Vector2 tangent = new Vector2(-normal.y, normal.x);
        float slide = Vector2.Dot(relative, tangent);
        float tangentCrossA = Cross(armA, tangent), tangentCrossB = Cross(armB, tangent);
        float tangentMass = invMassA + invMassB + tangentCrossA * tangentCrossA * invInertiaA + tangentCrossB * tangentCrossB * invInertiaB;
        float jt = Mathf.Clamp(slide / tangentMass, -friction * j, friction * j);

        // Impulse on b; a gets the opposite
        Vector2 p = normal * j + tangent * jt;
        CrashResult result = default;
        result.DeltaVelocityA = -p * invMassA;
        result.DeltaVelocityB = p * invMassB;
        // Torque is Cross(arm, force) counter-clockwise on a map with x right and z up; a heading turns clockwise
        result.SpinA = Cross(armA, p) * invInertiaA * spinScale;
        result.SpinB = -Cross(armB, p) * invInertiaB * spinScale;
        result.Impulse = j;
        return result;
    }

    private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
}
