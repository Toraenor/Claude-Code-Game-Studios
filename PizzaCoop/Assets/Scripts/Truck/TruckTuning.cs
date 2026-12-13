using UnityEngine;

/// <summary>
/// Every tuning value for truck handling and the chase camera.
/// Implements story-001 (design/game-brief.md, MVP feature 2). Defaults are the
/// values of prototypes/pizza-rush-2/config.js. Units: metres, seconds, radians.
/// </summary>
[CreateAssetMenu(fileName = "TruckTuning", menuName = "PizzaRush/Truck Tuning")]
public class TruckTuning : ScriptableObject
{
    [Header("Speed")]
    [Tooltip("Top speed on asphalt (m/s).")]
    public float maxSpeed = 26f;
    [Tooltip("Throttle acceleration at low speed (m/s^2); fades near top speed.")]
    public float accel = 8f;
    [Tooltip("How much acceleration fades near top speed: accel x (1 - fade x (speed/top)^2). 0 = no fade.")]
    public float throttleFade = 0.7f;
    [Tooltip("Brake deceleration at full input (m/s^2).")]
    public float brake = 16f;
    [Tooltip("Deceleration when no input is given (m/s^2).")]
    public float coastDrag = 0.8f;
    [Tooltip("Top speed in reverse (m/s): clearly slower than forward.")]
    public float reverseMaxSpeed = 8f;
    [Tooltip("Reverse acceleration at full brake input (m/s^2).")]
    public float reverseAccel = 6f;
    [Tooltip("The brake reverses the truck once its forward speed is at or below this (m/s); above it the brake slows it.")]
    public float reverseEngageSpeed = 0.5f;
    [Tooltip("Top speed on the gravel shoulder (m/s).")]
    public float offroadMax = 11f;
    [Tooltip("Deceleration while above the current top speed, on asphalt (m/s^2).")]
    public float overSpeedDragRoad = 5f;
    [Tooltip("Deceleration while above the current top speed, on gravel (m/s^2).")]
    public float overSpeedDragOffroad = 12f;

    [Header("Steering")]
    [Tooltip("Steering lock at standstill (rad).")]
    public float steerMax = 0.5f;
    [Tooltip("Speed (m/s) at which the steering lock has halved.")]
    public float steerFalloff = 9f;
    [Tooltip("How fast the wheel angle eases toward its target (rad/s).")]
    public float steerRate = 1.8f;
    [Tooltip("Distance between the axles (m).")]
    public float wheelbase = 3.6f;
    [Tooltip("Sideways pull cap (m/s^2); yaw rate is clamped to this / speed.")]
    public float gripMax = 13f;
    [Tooltip("Rate at which sideways sliding dies away (1/s).")]
    public float grip = 6f;
    [Tooltip("Drift starts building above this speed (m/s) and is full at the top speed. Below it the truck grips normally.")]
    public float driftMinSpeed = 14f;
    [Tooltip("Share of the truck's momentum left behind as it turns at full drift (0 = none, 1 = glued to its old direction).")]
    [Range(0f, 1f)] public float driftSlip = 0.8f;
    [Tooltip("Rate at which sideways sliding dies away at full drift (1/s), instead of Grip: lower slides longer.")]
    public float driftGrip = 1.8f;
    [Tooltip("Heading may not differ from the road heading by more than this (rad).")]
    public float headingClamp = 1.2f;
    [Tooltip("Metres in from the asphalt edge where the truck counts as off the road.")]
    public float asphaltEdgeMargin = 0.6f;

    [Header("Reset")]
    [Tooltip("Seconds before reset can be used again.")]
    public float resetCooldown = 1.5f;
    [Tooltip("Fraction of forward speed kept by a reset.")]
    public float resetSpeedFactor = 0.3f;

    [Header("Suspension, jumps and oil (story 002)")]
    [Tooltip("Body spring stiffness (1/s^2).")]
    public float suspensionK = 140f;
    [Tooltip("Body spring damping (1/s).")]
    public float suspensionC = 9f;
    [Tooltip("Lowest the body can sink on its springs (m, negative).")]
    public float bodyMin = -0.35f;
    [Tooltip("Highest the body can rise on its springs (m).")]
    public float bodyMax = 0.6f;
    [Tooltip("Gravity while airborne (m/s^2).")]
    public float gravity = 9.8f;
    [Tooltip("Launch speed up off a ramp lip = forward speed x this, plus the ramp's own climb rate.")]
    public float rampLaunch = 0.3f;
    [Tooltip("The truck leaves the ground when the surface drops by more than this in one step (m).")]
    public float launchMinDrop = 0.5f;
    [Tooltip("Share of the landing speed that kicks the body spring.")]
    public float landingKick = 0.2f;
    [Tooltip("Sideways slide dies away at this rate on oil (1/s), instead of Grip.")]
    public float oilGrip = 0.6f;
    [Tooltip("Steering is scaled by this on oil.")]
    public float oilSteerFactor = 0.35f;
    [Tooltip("Steering is scaled by this while airborne.")]
    public float airSteerFactor = 0.15f;
    [Tooltip("An oil spin fades at this rate (1/s).")]
    public float spinDecay = 2.5f;

    [Header("Chase camera")]
    [Tooltip("Metres behind the truck.")]
    public float cameraBack = 12f;
    [Tooltip("Metres above the truck.")]
    public float cameraUp = 5.8f;
    [Tooltip("Exponential smoothing rate (1/s); higher is tighter.")]
    public float cameraSmoothing = 7f;
    [Tooltip("Field of view at standstill (degrees).")]
    public float cameraFovBase = 60f;
    [Tooltip("Extra degrees of field of view at top speed.")]
    public float cameraFovSpeedGain = 12f;
    [Tooltip("Speed fraction (speed / top speed) above which the field of view stops widening.")]
    public float cameraFovSpeedCap = 1.2f;
    [Tooltip("Extra degrees of field of view while the oven turbo burns (story 009).")]
    public float cameraBoostFovGain = 14f;
    [Tooltip("How fast the boost field of view eases in and out (1/s).")]
    public float cameraBoostFovRate = 6f;
    [Tooltip("The camera looks at the point this many metres ahead of the truck.")]
    public float cameraLookAhead = 16f;
    [Tooltip("Height of the look-at point above the truck (m).")]
    public float cameraLookHeight = 1f;
}
