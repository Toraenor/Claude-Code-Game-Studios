using UnityEngine;

/// <summary>
/// Values of the cook's procedural animation (the monkey, <see cref="CookCharacter"/>). Implements story-013
/// (design/game-brief.md, MVP features 2 and 3: the cook in the truck kitchen, and the Look). The numbers are starting
/// values to tune by playing. Units: metres, seconds, degrees, hertz; springs are per second (stiffness = angular
/// frequency squared, damping = per-second decay).
/// </summary>
[CreateAssetMenu(fileName = "CookCharacterTuning", menuName = "PizzaRush/Cook Character Tuning")]
public class CookCharacterTuning : ScriptableObject
{
    [Header("Blending")]
    [Tooltip("How fast the limb poses follow their target (1/s). Higher is snappier.")]
    public float poseSharpness = 14f;
    [Tooltip("Largest time step the springs integrate in one go (s); longer frames are split.")]
    public float springStep = 0.008f;

    [Header("Idle")]
    [Tooltip("Breaths per second.")]
    public float breathSpeed = 0.45f;
    [Tooltip("The body squashes and stretches by this much when breathing (fraction, 0.03 = 3 percent).")]
    public float breathSquash = 0.03f;
    [Tooltip("The head looks around this far either side (degrees).")]
    public float lookAroundYaw = 28f;
    [Tooltip("Looks-around per second.")]
    public float lookAroundSpeed = 0.2f;
    [Tooltip("Arms hang this far out from the body at rest (degrees).")]
    public float restArmOut = 8f;
    [Tooltip("Idle sway of the arms (degrees).")]
    public float idleArmSway = 4f;

    [Header("Waddle walk")]
    [Tooltip("Walk cycles (one left+right stride) per metre walked: the phase advances by speed times this. 0.73 gives about 1.9 cycles/s at 2.6 m/s.")]
    public float stepsPerMetre = 0.73f;
    [Tooltip("Never cycle faster than this many walk cycles per second, whatever the speed.")]
    public float maxCyclesPerSecond = 2.2f;
    [Tooltip("Leg swing at full walking speed (degrees).")]
    public float legSwing = 28f;
    [Tooltip("Arm swing at full walking speed (degrees).")]
    public float armSwing = 20f;
    [Tooltip("Side-to-side roll of the whole body at full walking speed (degrees).")]
    public float waddleRoll = 5f;
    [Tooltip("Bounce of the body at each step at full walking speed (m).")]
    public float waddleBob = 0.05f;
    [Tooltip("Body squash at each footfall at full walking speed (fraction).")]
    public float stepSquash = 0.05f;
    [Tooltip("Slower than this the cook counts as standing (m/s).")]
    public float standSpeed = 0.15f;
    [Tooltip("Walking speed that gives the full walk pose (m/s). 0 or less uses the kitchen's walk speed.")]
    public float fullSpeed = 0f;

    [Header("Reach (the act button has something to do)")]
    [Tooltip("Reach only while moving slower than this (m/s).")]
    public float reachMaxSpeed = 0.6f;
    [Tooltip("The reaching arm swings forward this far (degrees from hanging).")]
    public float reachArm = 85f;
    [Tooltip("The reaching arm stretches by this much along its length (fraction, 0.35 = 35 percent longer).")]
    public float reachStretch = 0.35f;
    [Tooltip("The body leans forward this far into the reach (degrees).")]
    public float reachLean = 9f;
    [Tooltip("Pulse of the stretching hand (fraction of the stretch) and its speed (Hz).")]
    public float reachPulse = 0.12f;
    public float reachPulseSpeed = 3f;

    [Header("Carry")]
    [Tooltip("The right arm is held forward and up this far while carrying (degrees from hanging).")]
    public float carryArmRight = 70f;
    [Tooltip("The left arm helps, this far forward (degrees).")]
    public float carryArmLeft = 35f;
    [Tooltip("Whole body leans back by this much under the load (degrees).")]
    public float carryLean = -3f;
    [Tooltip("The held item sits this far from HandAnchor_R, in the character's own axes (m).")]
    public Vector3 heldOffset = new Vector3(0f, 0.02f, 0f);

    [Header("Jolt (the truck shoves the cook)")]
    [Tooltip("Lean of the whole body against the push, per m/s^2 of push (degrees).")]
    public float joltLeanPerAccel = 0.45f;
    [Tooltip("Largest jolt lean (degrees).")]
    public float joltLeanMax = 28f;
    [Tooltip("A push above the walking acceleration by this much (m/s^2) starts the flail.")]
    public float flailThreshold = 8f;
    [Tooltip("Push (m/s^2 above walking) for the full flail.")]
    public float flailFull = 40f;
    [Tooltip("Flailing arm swing (degrees) and speed (Hz).")]
    public float flailArm = 70f;
    public float flailSpeed = 5f;
    [Tooltip("The flail dies away after this many seconds without a push.")]
    public float flailDecaySeconds = 0.35f;
    [Tooltip("Spring of the body's lean: stiffness and damping. Underdamped, so the body wobbles back.")]
    public float leanStiffness = 140f;
    public float leanDamping = 11f;
    [Tooltip("How fast the push felt from the truck's own acceleration is smoothed (1/s).")]
    public float accelSmoothing = 10f;

    [Header("Stumble")]
    [Tooltip("The body falls back by this much while stumbling (degrees).")]
    public float stumbleTilt = 58f;
    [Tooltip("The body drops this far while stumbling (m, downwards).")]
    public float stumbleDrop = 0.12f;
    [Tooltip("Both arms fly out and up while stumbling (degrees to the side, 180 = straight up).")]
    public float stumbleArms = 125f;
    [Tooltip("Legs kick this far, this fast (degrees, Hz).")]
    public float stumbleKick = 40f;
    public float stumbleKickSpeed = 6f;
    [Tooltip("Squash while sliding: wider and lower (fraction).")]
    public float stumbleSquash = 0.12f;
    [Tooltip("Seconds before the end of the stumble the cook starts to get up (the recovery overshoots, see the lean spring).")]
    public float stumbleRecoverLead = 0.12f;

    [Header("Airborne")]
    [Tooltip("Both arms up (degrees to the side, 180 = straight up) and their flutter (degrees, Hz).")]
    public float airArms = 165f;
    public float airFlutter = 18f;
    public float airFlutterSpeed = 8f;
    [Tooltip("Legs paddle this far, this fast (degrees, Hz).")]
    public float airLegs = 30f;
    public float airLegSpeed = 7f;
    [Tooltip("The body stretches tall while airborne (fraction).")]
    public float airStretch = 0.1f;
    [Tooltip("The head tips back by this much (degrees).")]
    public float airHeadPitch = -18f;
    [Tooltip("Landing: squash on touching down (fraction) and how fast it fades (1/s).")]
    public float landSquash = 0.2f;
    public float landSquashDecay = 7f;

    [Header("Oops (dropped what was held)")]
    [Tooltip("Seconds the oops reaction lasts.")]
    public float oopsSeconds = 0.8f;
    [Tooltip("Arms thrown up and open (degrees to the side) and the head shaking (degrees, Hz).")]
    public float oopsArms = 120f;
    public float oopsHeadShake = 25f;
    public float oopsShakeSpeed = 4f;
    [Tooltip("The body hops back by this much (degrees pitch) and squashes (fraction).")]
    public float oopsLean = -10f;
    public float oopsSquash = 0.08f;

    [Header("Secondary motion: hat, ears, tail (springs fed by the truck's acceleration)")]
    [Tooltip("Hat: spring stiffness, damping, tilt per m/s^2 pushed (degrees) and largest tilt (degrees).")]
    public float hatStiffness = 90f;
    public float hatDamping = 5f;
    public float hatTiltPerAccel = 0.9f;
    public float hatTiltMax = 40f;
    [Tooltip("Ears: spring stiffness, damping, tilt per m/s^2 (degrees), largest tilt, and how far they flap out on a vertical push (degrees per m/s^2).")]
    public float earStiffness = 120f;
    public float earDamping = 4.5f;
    public float earTiltPerAccel = 1.3f;
    public float earTiltMax = 55f;
    public float earFlapPerAccel = 2.0f;
    [Tooltip("Tail: spring stiffness, damping, swing per m/s^2 (degrees), largest swing per segment (degrees). Each segment follows the one before it.")]
    public float tailStiffness = 70f;
    public float tailDamping = 4f;
    public float tailSwingPerAccel = 1.1f;
    public float tailSwingMax = 45f;
    [Tooltip("Tail wag while walking at full speed (degrees) and idle sway (degrees).")]
    public float tailWagWalk = 10f;
    public float tailIdleSway = 5f;
    [Tooltip("Vertical acceleration (m/s^2) is multiplied by this before it moves the springs (the cook's own bounces count for less than the truck's).")]
    public float verticalShare = 0.5f;
}
