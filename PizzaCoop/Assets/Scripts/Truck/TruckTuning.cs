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
    [Tooltip("Brake deceleration at full input (m/s^2).")]
    public float brake = 16f;
    [Tooltip("Deceleration when no input is given (m/s^2).")]
    public float coastDrag = 0.8f;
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
    [Tooltip("Heading may not differ from the road heading by more than this (rad).")]
    public float headingClamp = 1.2f;
    [Tooltip("Metres in from the asphalt edge where the truck counts as off the road.")]
    public float asphaltEdgeMargin = 0.6f;

    [Header("Reset")]
    [Tooltip("Seconds before reset can be used again.")]
    public float resetCooldown = 1.5f;
    [Tooltip("Fraction of forward speed kept by a reset.")]
    public float resetSpeedFactor = 0.3f;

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
    [Tooltip("The camera looks at the point this many metres ahead of the truck.")]
    public float cameraLookAhead = 16f;
    [Tooltip("Height of the look-at point above the truck (m).")]
    public float cameraLookHeight = 1f;
}
