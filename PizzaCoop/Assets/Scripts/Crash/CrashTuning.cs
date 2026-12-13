using UnityEngine;

/// <summary>
/// Every tuning value of the crash chaos: vehicle masses and the impulse model, car tumbling, launches,
/// the driver's penalty and the feedback (shake, hit-stop, debris, squash).
/// Implements story-006 (design/game-brief.md, MVP feature 4, revised after play). The numbers are starting
/// values to tune by playing. Units: metres, seconds, m/s, radians unless a tooltip says otherwise.
/// </summary>
[CreateAssetMenu(fileName = "CrashTuning", menuName = "PizzaRush/Crash Tuning")]
public class CrashTuning : ScriptableObject
{
    [Header("Masses (kg): sedan < truck < van < tractor")]
    public float sedanMass = 1200f;
    public float truckMass = 2200f;
    public float vanMass = 3000f;
    public float tractorMass = 5500f;

    [Header("Impulse model")]
    [Tooltip("Share of the closing speed that bounces back in a crash (0 = sticks, 1 = perfect bounce).")]
    public float restitution = 0.7f;
    [Tooltip("Same, for the fence.")]
    public float fenceRestitution = 0.4f;
    [Tooltip("Sliding friction at the contact (share of the normal impulse): a scrape drags and turns both vehicles.")]
    public float friction = 0.15f;
    [Tooltip("Share of the rectangle's moment of inertia a vehicle has: lower spins more.")]
    public float inertiaScale = 1.2f;
    [Tooltip("Multiplies the spin a hit gives. Above 1 it is exaggerated.")]
    public float spinScale = 0.6f;
    [Tooltip("How far ahead of the truck's middle it meets the fence (m): off-centre, so a fence hit also turns the truck.")]
    public float fenceContactAhead = 0.8f;
    [Tooltip("The most yaw rate a crash adds to the truck (rad/s).")]
    public float crashSpinMax = 1.2f;
    [Tooltip("A crash's spin on the truck fades at this rate (1/s); higher is a shorter swing.")]
    public float crashSpinDecay = 6f;
    [Tooltip("A hit that changes the truck's speed by less than this has severity 0 (m/s).")]
    public float severityMinDeltaV = 2f;
    [Tooltip("A hit that changes the truck's speed by this much has full severity (m/s).")]
    public float severityMaxDeltaV = 12f;

    [Header("Truck: body and launch")]
    [Tooltip("Body spring kick of a crash: base + speed change x factor (m/s).")]
    public float bodyKickBase = 1f;
    public float bodyKickPerSpeed = 0.15f;
    [Tooltip("A crash closing faster than this (m/s) can throw the truck into the air.")]
    public float launchMinClosing = 32f;
    [Tooltip("Same, for the fence: higher, so hitting the fence rolls the truck only when it is slammed in almost head-on at speed (m/s).")]
    public float fenceLaunchMinClosing = 40f;
    [Tooltip("Upward speed of a launch: base + (closing speed - threshold) x factor, at most the cap (m/s).")]
    public float launchUpBase = 4f;
    public float launchUpPerSpeed = 0.4f;
    public float launchUpMax = 8f;
    [Tooltip("Turns the truck rolls during a launch (a whole number lands it upright).")]
    public float launchRollTurns = 1f;
    [Tooltip("How fast a small leftover roll settles after landing (1/s).")]
    public float rollSettle = 8f;
    [Tooltip("The rolling truck is lifted by this x |sin(roll)| so it does not sink into the road (m).")]
    public float rollLift = 1.2f;

    [Header("Driver penalty (fades out; size scales with severity)")]
    [Tooltip("Seconds the penalty lasts at the lowest severity.")]
    public float penaltyMinSeconds = 2f;
    [Tooltip("Seconds the penalty lasts at full severity.")]
    public float penaltyMaxSeconds = 5f;
    [Tooltip("Steering pull at full severity: wheel angle added toward one side (rad).")]
    public float penaltyPullAngle = 0.1f;
    [Tooltip("Share of the top speed lost at full severity (0..1).")]
    public float penaltyTopSpeedLoss = 0.4f;
    [Tooltip("Body wobble at full severity (degrees of roll).")]
    public float penaltyWobbleDegrees = 4f;
    [Tooltip("Body wobble rate (Hz).")]
    public float penaltyWobbleHz = 2.5f;
    [Tooltip("A hit turning the truck by less than this (rad/s) pulls to the other side than the last pull.")]
    public float penaltyPullSpinMin = 0.05f;

    [Header("Feedback: squash and stretch")]
    [Tooltip("Peak squash of the truck at full severity (share of its size).")]
    public float squashAmount = 0.22f;
    [Tooltip("Spring stiffness of the squash (1/s^2).")]
    public float squashStiffness = 500f;
    [Tooltip("Spring damping of the squash (1/s).")]
    public float squashDamping = 12f;

    [Header("Feedback: strength")]
    [Tooltip("Even the softest crash gets this share of the feedback (0..1); harder hits get up to full.")]
    public float feedbackFloor = 0.25f;

    [Header("Feedback: camera shake")]
    [Tooltip("Shake offset at full strength (m).")]
    public float shakeOffset = 0.5f;
    [Tooltip("Shake roll at full strength (degrees).")]
    public float shakeRoll = 3f;
    [Tooltip("Shake speed (noise cycles per second).")]
    public float shakeFrequency = 22f;
    [Tooltip("Shake fades at this rate (1/s).")]
    public float shakeDecay = 4f;

    [Header("Feedback: hit-stop (real time, the game slows for a moment)")]
    [Tooltip("Crashes below this severity have no hit-stop (0..1).")]
    public float hitStopMinSeverity = 0.3f;
    [Tooltip("Seconds at the lowest severity.")]
    public float hitStopMinSeconds = 0.04f;
    [Tooltip("Seconds at full severity.")]
    public float hitStopMaxSeconds = 0.14f;
    [Tooltip("Time scale during the hit-stop.")]
    public float hitStopTimeScale = 0.05f;

    [Header("Feedback: debris and sparks")]
    [Tooltip("Particles at the lowest and at full strength.")]
    public int debrisMinCount = 8;
    public int debrisMaxCount = 40;
    [Tooltip("Speed multiplier of the particles at the lowest and at full strength (the prefab has a base speed).")]
    public float debrisMinSpeed = 3f;
    public float debrisMaxSpeed = 9f;
    [Tooltip("Debris systems kept for reuse.")]
    public int debrisPoolSize = 4;

    [Header("Cars: tumbling")]
    [Tooltip("A knocked car slides: its speed fades at this rate (1/s).")]
    public float knockFriction = 1.2f;
    [Tooltip("Its spin fades at this rate (1/s).")]
    public float knockSpinDecay = 1.5f;
    [Tooltip("A knocked car does not recover before this many seconds.")]
    public float knockMinSeconds = 0.8f;
    [Tooltip("It recovers once slower than this (m/s) ...")]
    public float knockRecoverSpeed = 2.5f;
    [Tooltip("... or after this many seconds, whatever its speed.")]
    public float knockMaxSeconds = 3f;
    [Tooltip("After recovering, a car straightens up at this rate (1/s).")]
    public float knockStraighten = 3f;
    [Tooltip("No car is knocked faster than this (m/s).")]
    public float maxKnockSpeed = 30f;
    [Tooltip("Share of its speed a knocked car keeps when it bounces off the fence.")]
    public float knockFenceBounce = 0.5f;
    [Tooltip("Hop of a knocked car: upward speed per m/s of speed change.")]
    public float carHopPerSpeed = 0.25f;
    public float carHopMax = 4f;
    public float carGravity = 14f;
    [Tooltip("Lean of a spinning car in degrees per rad/s of spin, at most the cap.")]
    public float carTiltPerSpin = 3f;
    public float carTiltMax = 25f;

    [Header("Cars bumping cars")]
    [Tooltip("A knocked car bumps another car only if they close faster than this (m/s).")]
    public float carBumpMinSpeed = 2f;
    [Tooltip("Seconds before a car can be bumped by a car again.")]
    public float carBumpCooldown = 0.4f;

    /// <summary>Mass of a traffic car kind in kg.</summary>
    public float Mass(CarKind kind) => kind == CarKind.Van ? vanMass : kind == CarKind.Tractor ? tractorMass : sedanMass;

    /// <summary>Moment of inertia (kg m^2) of a vehicle of this mass and hit box.</summary>
    public float Inertia(float mass, Vector2 size) => inertiaScale * mass * (size.x * size.x + size.y * size.y) / 12f;

    /// <summary>Severity 0..1 of a hit that changed the truck's speed by this much (m/s).</summary>
    public float Severity(float deltaSpeed) => Mathf.Clamp01(Mathf.InverseLerp(severityMinDeltaV, severityMaxDeltaV, deltaSpeed));

    /// <summary>Feedback strength 0..1 of a crash of this severity: the floor at 0, full at 1.</summary>
    public float Strength(float severity) => Mathf.Lerp(feedbackFloor, 1f, Mathf.Clamp01(severity));

    /// <summary>Upward launch speed (m/s) of a crash closing at this speed, or 0 when it is below <paramref name="minClosing"/> and too slow to launch.</summary>
    public float LaunchSpeed(float closingSpeed, float minClosing) =>
        closingSpeed < minClosing ? 0f : Mathf.Min(launchUpMax, launchUpBase + (closingSpeed - minClosing) * launchUpPerSpeed);
}
