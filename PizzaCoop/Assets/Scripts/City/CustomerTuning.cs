using UnityEngine;

/// <summary>
/// Values of the customer who waits at each delivery stop: where they stand, when they react and how their procedural
/// animation moves. Implements story-012 (design/game-brief.md, MVP feature 4, delivery step). The numbers are
/// starting values to tune by playing. Units: metres, seconds, degrees, hertz.
/// </summary>
[CreateAssetMenu(fileName = "CustomerTuning", menuName = "PizzaRush/Customer Tuning")]
public class CustomerTuning : ScriptableObject
{
    [Header("Placing")]
    [Tooltip("The customer stands this far beyond the asphalt edge of the stop's street, on the sidewalk (m). Street half-width + this must stay inside the delivery zone radius.")]
    public float curbClearance = 1.5f;
    [Tooltip("A customer is not placed closer than this to the district's outer edge (m); the side facing the wall is skipped.")]
    public float edgeMargin = 2f;

    [Header("Reactions")]
    [Tooltip("The customer waves when the truck is this close (m).")]
    public float waveDistance = 40f;
    [Tooltip("The customer looks impatient when the timer is at or below this (s). Same value as the HUD timer's warning.")]
    public float hurrySeconds = 20f;
    [Tooltip("How fast the pose follows its target (1/s). Higher is snappier.")]
    public float poseSharpness = 12f;
    [Tooltip("The head follows the truck up to this angle either side while it is near (degrees).")]
    public float lookLimit = 70f;

    [Header("Idle")]
    [Tooltip("Height of the idle bob (m).")]
    public float idleBobHeight = 0.015f;
    [Tooltip("Idle bob and sway speed (Hz).")]
    public float idleSpeed = 0.8f;
    [Tooltip("Idle sway of the arms (degrees).")]
    public float idleArmSway = 4f;
    [Tooltip("Arms hang this far out from the body at rest (degrees).")]
    public float restArmOut = 6f;

    [Header("Wave (truck near)")]
    [Tooltip("The waving arm's raise to the side (degrees, 180 = straight up).")]
    public float waveArmAngle = 140f;
    [Tooltip("Swing of the waving arm either side (degrees).")]
    public float waveSwing = 25f;
    [Tooltip("Waves per second.")]
    public float waveSpeed = 2.2f;

    [Header("Hurry (timer low)")]
    [Tooltip("Both arms' raise to the side (degrees).")]
    public float hurryArmAngle = 150f;
    [Tooltip("Swing of the arms either side (degrees).")]
    public float hurrySwing = 18f;
    [Tooltip("Shakes per second.")]
    public float hurrySpeed = 4.5f;
    [Tooltip("Foot-tap swing of a leg (degrees).")]
    public float hurryTap = 12f;

    [Header("Blocked")]
    [Tooltip("Shrug (empty rack): arms out to the side (degrees).")]
    public float shrugArmOut = 40f;
    [Tooltip("Shrug: forearms forward (degrees).")]
    public float shrugArmForward = 35f;
    [Tooltip("Shrug: head shake either side (degrees).")]
    public float shakeAngle = 25f;
    [Tooltip("Shrug: head shakes per second.")]
    public float shakeSpeed = 3f;
    [Tooltip("Too fast: the customer steps back from the street by this much (m).")]
    public float stepBackDistance = 1.2f;
    [Tooltip("Too fast: arms forward, pumping down to slow the truck (degrees from hanging).")]
    public float slowDownArmAngle = 80f;
    [Tooltip("Too fast: swing of the pumping arms (degrees).")]
    public float slowDownSwing = 20f;
    [Tooltip("Too fast: pumps per second.")]
    public float slowDownSpeed = 3.5f;

    [Header("Hand-off")]
    [Tooltip("Seconds the pizza box takes from the truck to the customer's hands.")]
    public float boxFlightSeconds = 0.6f;
    [Tooltip("Height of the box's arc above the straight line between truck and customer (m).")]
    public float boxArcHeight = 1.5f;
    [Tooltip("The box leaves the truck this high above the truck's position (m).")]
    public float boxStartHeight = 1.8f;
    [Tooltip("The box ends this high above the customer's feet (m).")]
    public float catchHeight = 1.15f;
    [Tooltip("The box ends this far in front of the customer (m).")]
    public float catchReach = 0.3f;
    [Tooltip("Arms forward to catch (degrees from hanging).")]
    public float catchArmAngle = 75f;
    [Tooltip("The box turns at this speed in flight (degrees per second).")]
    public float boxSpin = 300f;

    [Header("Cheer and leaving")]
    [Tooltip("Seconds the customer cheers after the catch before walking off.")]
    public float cheerSeconds = 0.9f;
    [Tooltip("Arms up in the cheer (degrees to the side, 180 = straight up).")]
    public float cheerArmAngle = 165f;
    [Tooltip("Jump height of the cheer (m).")]
    public float jumpHeight = 0.3f;
    [Tooltip("Jumps per second.")]
    public float jumpSpeed = 2.2f;
    [Tooltip("Seconds the customer walks away from the street after the cheer; they shrink out over the last part.")]
    public float leaveSeconds = 1.1f;
    [Tooltip("Walking speed when leaving (m/s).")]
    public float walkSpeed = 1.6f;
    [Tooltip("Seconds of the shrink-out at the end of leaving.")]
    public float shrinkSeconds = 0.25f;
    [Tooltip("Leg swing of the walk (degrees).")]
    public float walkLegSwing = 28f;
    [Tooltip("Steps per second of the walk.")]
    public float walkStepSpeed = 2.4f;
    [Tooltip("Seconds to turn round before walking off.")]
    public float turnSeconds = 0.35f;

    [Header("Slump (run lost)")]
    [Tooltip("Head hangs forward (degrees).")]
    public float slumpHead = 40f;
    [Tooltip("Whole body leans forward (degrees).")]
    public float slumpLean = 10f;
}
