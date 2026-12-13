using UnityEngine;

/// <summary>
/// The values of one handling feel: steering and grip, the steering lag and the body's roll and pitch.
/// Two of them live in <see cref="HandlingTuning"/>: Calm (story 001's numbers, nothing extra) and Nervous.
/// </summary>
[System.Serializable]
public class HandlingProfile
{
    [Header("Steering")]
    [Tooltip("Steering lock at standstill (rad).")]
    public float steerMax = 0.5f;
    [Tooltip("Speed (m/s) at which the steering lock has halved: higher keeps the steering sharper at speed.")]
    public float steerFalloff = 9f;
    [Tooltip("Calm steering: how fast the wheel angle eases toward its target (rad/s). With spring steering it caps the wheel speed.")]
    public float steerRate = 1.8f;
    [Tooltip("Sideways pull cap (m/s^2); yaw rate is clamped to this / speed.")]
    public float gripMax = 13f;
    [Tooltip("Rate at which sideways sliding dies away (1/s).")]
    public float grip = 6f;
    [Tooltip("Drift starts building above this speed (m/s) and is full at the top speed.")]
    public float driftMinSpeed = 14f;
    [Tooltip("Share of the truck's momentum left behind as it turns at full drift (0..1).")]
    [Range(0f, 1f)] public float driftSlip = 0.8f;
    [Tooltip("Rate at which sideways sliding dies away at full drift (1/s): lower slides longer.")]
    public float driftGrip = 1.8f;

    [Header("Steering lag and overshoot")]
    [Tooltip("On: the wheel angle follows a damped spring (short lag, small overshoot). Off: it eases at Steer Rate.")]
    public bool springSteer;
    [Tooltip("Spring frequency of the wheel (Hz): higher is quicker.")]
    public float steerSpringHz = 3.2f;
    [Tooltip("Spring damping ratio: 1 = no overshoot, lower overshoots more (0.65 is about 7%).")]
    public float steerSpringDamping = 0.65f;
    [Tooltip("The wheel can overshoot the steering lock by this share.")]
    public float steerOvershootLimit = 0.2f;

    [Header("Body (visual)")]
    [Tooltip("Degrees of body roll per m/s^2 of cornering acceleration. 0 = no roll.")]
    public float rollPerAccel;
    [Tooltip("Largest cornering roll (degrees).")]
    public float rollMax = 8f;
    [Tooltip("Degrees of nose dip per m/s^2 of braking (nose lifts when accelerating). 0 = no pitch.")]
    public float pitchPerAccel;
    [Tooltip("Largest pitch from braking or accelerating (degrees).")]
    public float pitchMax = 9f;
    [Tooltip("Spring frequency of the body's roll and pitch (Hz).")]
    public float bodySpringHz = 3.5f;
    [Tooltip("Damping ratio of the body's roll and pitch: below 1 it bounces.")]
    public float bodySpringDamping = 0.4f;
}

/// <summary>
/// Every tuning value for the nervous handling of story 009: the Calm and Nervous profiles, the handbrake drift,
/// the Rush meter and its boost, brake weight, how the driving reaches the cook, and the air and landings.
/// Implements story-009 (design/game-brief.md, MVP feature 2 and 3). Units: metres, seconds, radians unless a tooltip says degrees.
/// Tick <see cref="useCalm"/> to get story 001's feel back: the Calm profile, and no handbrake, Rush meter, boost,
/// cook impulses or air control.
/// </summary>
[CreateAssetMenu(fileName = "HandlingTuning", menuName = "PizzaRush/Handling Tuning")]
public class HandlingTuning : ScriptableObject
{
    [Header("Profile")]
    [Tooltip("On: story 001's calm handling with none of the story-009 extras. Off: the nervous handling.")]
    public bool useCalm;
    [Tooltip("Story 001's values, kept for A/B comparison.")]
    public HandlingProfile calm = new HandlingProfile();
    [Tooltip("The twitchy handling.")]
    public HandlingProfile nervous = new HandlingProfile
    {
        steerMax = 0.62f,
        steerFalloff = 22f,
        steerRate = 6f,
        gripMax = 20f,
        grip = 9f,
        driftMinSpeed = 12f,
        driftSlip = 0.9f,
        driftGrip = 2.5f,
        springSteer = true,
        rollPerAccel = 0.6f,
        pitchPerAccel = 0.3f,
    };

    /// <summary>The profile in use.</summary>
    public HandlingProfile Active => useCalm ? calm : nervous;

    /// <summary>True when the story-009 extras (handbrake, Rush, boost, cook impulses, air control) are on.</summary>
    public bool Extras => !useCalm;

    [Header("Handbrake drift")]
    [Tooltip("The handbrake only bites above this forward speed (m/s).")]
    public float handbrakeMinSpeed = 7f;
    [Tooltip("Yaw rate kick toward the steering side when the handbrake is pulled (rad/s; it fades at the truck's spin decay).")]
    public float handbrakeKickSpin = 1.5f;
    [Tooltip("The angle between the nose and the direction of travel the drift holds (rad).")]
    public float handbrakeAngle = 0.55f;
    [Tooltip("How hard the drift pulls toward that angle (1/s). Steering into or against the drift shifts the angle.")]
    public float handbrakeHold = 4f;
    [Tooltip("Rate at which sideways sliding dies away while the handbrake is held (1/s): lower slides longer.")]
    public float handbrakeGrip = 0.7f;
    [Tooltip("Share of the momentum left behind as the nose swings while the handbrake is held (0..1).")]
    [Range(0f, 1f)] public float handbrakeSlip = 1f;
    [Tooltip("Speed lost to the handbrake while held (m/s^2).")]
    public float handbrakeDrag = 3f;
    [Tooltip("The truck counts as drifting beyond this angle between nose and travel (rad).")]
    public float driftMinSlip = 0.2f;
    [Tooltip("Snap-back: yaw rate per radian of drift angle added when the handbrake is released (rad/s per rad).")]
    public float releaseWhipRate = 4f;
    [Tooltip("Seconds after a release during which the swing of the nose throws the truck sideways (the lateral whip).")]
    public float releaseWhipSeconds = 0.4f;
    [Tooltip("A release only snaps back when the drift angle was beyond this (rad).")]
    public float releaseMinSlip = 0.15f;

    [Header("Brake drift (brake + steer at speed: a gentler slide than the handbrake)")]
    [Tooltip("Braking only starts a slide above this forward speed (m/s).")]
    public float brakeDriftMinSpeed = 12f;
    [Tooltip("Steering input beyond this (0..1) while braking starts the slide.")]
    public float brakeDriftSteer = 0.6f;
    [Tooltip("The angle between nose and travel the slide holds (rad); the handbrake's is larger.")]
    public float brakeDriftAngle = 0.35f;
    [Tooltip("How hard the slide pulls toward that angle (1/s).")]
    public float brakeDriftHold = 3f;
    [Tooltip("Rate at which sideways sliding dies away in the slide (1/s): higher grips more than the handbrake.")]
    public float brakeDriftGrip = 1.5f;
    [Tooltip("How fast the slide builds while braking and steering (1/s; 4 = a quarter second).")]
    public float brakeDriftBuildRate = 4f;
    [Tooltip("How fast the slide fades once the brake or steering is let go (1/s): the exit has no whip.")]
    public float brakeDriftReleaseRate = 10f;
    [Tooltip("Yaw rate kick toward the steering side when the slide starts (rad/s).")]
    public float brakeDriftKickSpin = 0.6f;
    [Tooltip("Share of the brake's slowing that still applies in a full slide (0..1).")]
    [Range(0f, 1f)] public float brakeDriftBrakeFactor = 0.5f;
    [Tooltip("Once sliding, the slide only holds while the brake stays pressed and steering stays at least this far (0..1), either way, so counter-steer holds it and a straight wheel ends it.")]
    public float brakeDriftSustainSteer = 0.4f;
    [Tooltip("Cook impulse when the slide starts: sideways kick toward the turn (m/s at top speed), smaller than the handbrake's.")]
    public float brakeDriftEntryImpulse = 1.5f;

    [Header("Drift exit (grip comes back fast once the inputs are let go)")]
    [Tooltip("Seconds after a handbrake release or the end of a brake drift during which the tyres bite hard.")]
    public float recoverSeconds = 0.5f;
    [Tooltip("Rate at which sideways sliding dies away while recovering or with the wheel straight (1/s): about 0.1 s per e-fold at 10.")]
    public float recoverGrip = 10f;
    [Tooltip("Steering input under this counts as a straight wheel: no slide is kept up at speed then (0..1).")]
    public float straightSteer = 0.1f;
    [Tooltip("Rate at which a drift's leftover yaw spin fades while recovering (1/s).")]
    public float recoverSpinDecay = 6f;

    [Header("Rush meter (0..1)")]
    [Tooltip("The meter starts the run with this much, so the first boost is there to try.")]
    public float startLevel = 0.5f;
    [Tooltip("Meter filled per second of drifting at the full handbrake angle.")]
    public float driftFillPerSecond = 0.3f;
    [Tooltip("Meter filled by one near miss.")]
    public float nearMissFill = 0.25f;
    [Tooltip("Meter filled by one clean landing.")]
    public float cleanLandingFill = 0.4f;
    [Tooltip("A crash takes this share of the meter at the lowest severity.")]
    public float crashDrainMin = 0.15f;
    [Tooltip("A crash takes this share of the meter at full severity.")]
    public float crashDrainMax = 0.6f;
    [Tooltip("Gap (m) between the truck's box and a car or hazard under which a pass counts as a near miss.")]
    public float nearMissDistance = 1.2f;
    [Tooltip("A gap at or under this (m) counts as contact, not a near miss.")]
    public float nearMissContactGap = 0.15f;
    [Tooltip("The truck and the other must close at least this fast (m/s) for a near miss.")]
    public float nearMissMinSpeed = 8f;
    [Tooltip("Radius (m) of a hazard (cone, pothole) for the near-miss gap.")]
    public float nearMissHazardRadius = 0.5f;
    [Tooltip("The truck's box for the near-miss gap (width, length in m).")]
    public Vector2 nearMissTruckSize = new Vector2(2.4f, 6.4f);
    [Tooltip("Where the middle of that box is, ahead of the truck's origin (m, negative = behind).")]
    public float nearMissTruckCenterZ = -0.55f;

    [Header("Oven turbo boost")]
    [Tooltip("The boost can start with at least this much meter.")]
    public float boostMinLevel = 0.15f;
    [Tooltip("Meter spent per second of boost.")]
    public float boostDrainPerSecond = 0.35f;
    [Tooltip("Extra forward acceleration while boosting (m/s^2).")]
    public float boostAccel = 32f;
    [Tooltip("Top speed while boosting, as a multiple of the normal top speed.")]
    public float boostTopSpeedFactor = 1.5f;

    [Header("Brake weight")]
    [Tooltip("Brake held at least this long (s) is a slam; a shorter press is a tap.")]
    public float slamHoldSeconds = 0.12f;
    [Tooltip("Brake input at or above this counts as pressed for slam and tap.")]
    public float brakePressedInput = 0.5f;
    [Tooltip("A slam or tap needs at least this share of top speed.")]
    public float brakeMinSpeedFraction = 0.4f;
    [Tooltip("Yaw rate kick toward the steering side from a brake tap, at top speed (rad/s): the truck pitches into the corner.")]
    public float tapTurnSpin = 0.5f;
    [Tooltip("Steering input beyond this turns a brake tap into a turn-in, and picks the side the handbrake kicks the rear out to.")]
    public float tapMinSteer = 0.2f;
    [Tooltip("Extra nose dip kick of a slam or a tap (degrees/s).")]
    public float pitchKick = 40f;

    [Header("Cook impulses (m/s, scaled by the share of top speed; each is a velocity change of the truck that the cook feels)")]
    [Tooltip("Forward kick when the boost starts (not scaled by speed).")]
    public float boostStartImpulse = 5f;
    [Tooltip("Sideways kick toward the turn when a drift starts.")]
    public float driftEntryImpulse = 2.5f;
    [Tooltip("Sideways kick against the drift when the handbrake is released and the truck snaps back.")]
    public float snapBackImpulse = 3f;
    [Tooltip("Backward kick when the brake is slammed.")]
    public float brakeSlamImpulse = 4f;

    [Header("Air and landings")]
    [Tooltip("Tilt speed the driver can give in the air (degrees/s per full input).")]
    public float airTiltRate = 60f;
    [Tooltip("Largest tilt in the air (degrees).")]
    public float airTiltMax = 25f;
    [Tooltip("Rate at which the tilt eases back to level in the air (1/s): light, so the driver has to hold it.")]
    public float airTiltLevelRate = 0.6f;
    [Tooltip("Rate at which the tilt settles to level once on the ground (1/s).")]
    public float airTiltSettleRate = 10f;
    [Tooltip("Landing at or under this many degrees off flat is clean.")]
    public float cleanLandingTilt = 8f;
    [Tooltip("Landing at or over this many degrees off flat is bad: the story-006 crash penalty.")]
    public float badLandingTilt = 22f;
    [Tooltip("Degrees off flat at which a bad landing is at full severity.")]
    public float badLandingTiltMax = 50f;
    [Tooltip("Severity (0..1) of a bad landing at the bad-landing tilt.")]
    public float badLandingSeverityMin = 0.35f;
    [Tooltip("Degrees counted per degree of slide (nose against travel) at touchdown, added to the tilt.")]
    public float landingSlipWeight = 1f;
    [Tooltip("Yaw rate kick (rad/s) of a bad landing, toward the side it was tilted or sliding.")]
    public float badLandingSpin = 1.2f;
}
