using UnityEngine;

/// <summary>
/// What a collision does to the truck, handed to <see cref="TruckController.ApplyImpulse"/> and raised to
/// feedback listeners (camera shake, hit-stop, debris) as <see cref="TruckController.OnHit"/>.
/// Implements story-006 (design/game-brief.md, MVP feature 4).
/// </summary>
public struct TruckHit
{
    /// <summary>World velocity change in m/s (x and z; y is ignored).</summary>
    public Vector3 DeltaVelocity;
    /// <summary>Yaw rate change in rad/s, positive = turns right.</summary>
    public float Spin;
    /// <summary>True for a crash (penalty, feedback and launch); false for a soft contact that only changes the motion.</summary>
    public bool IsCrash;
    /// <summary>Severity of the crash, 0..1; scales the penalty and the feedback.</summary>
    public float Severity;
    /// <summary>World position of the contact.</summary>
    public Vector3 Point;
    /// <summary>Upward launch speed in m/s; 0 for no launch.</summary>
    public float LaunchSpeed;
}
