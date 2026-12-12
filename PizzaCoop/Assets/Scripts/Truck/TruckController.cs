using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Arcade bicycle-model truck. Implements story-001 (design/game-brief.md, MVP feature 2),
/// ported from driveStep() in prototypes/pizza-rush-2/index.html.
/// Simulated on the fixed step in its own state (no Rigidbody); the transform is
/// interpolated between fixed steps so it renders smoothly at any frame rate.
/// Axes: +Z forward, +X right, heading is clockwise from +Z seen from above, so
/// positive steer turns right.
/// </summary>
public class TruckController : MonoBehaviour
{
    [SerializeField] private TruckTuning _tuning;
    [Tooltip("A component implementing IRoadSurface. Left empty, a straight road is added.")]
    [SerializeField] private MonoBehaviour _roadSource;

    private IRoadSurface _road;

    // Simulation state (world frame)
    private Vector3 _position;
    private float _heading;   // rad
    private float _forward;   // m/s along the heading
    private float _lateral;   // m/s to the right of the heading
    private float _steer;     // rad, current wheel angle
    private float _resetCooldownLeft;

    // Pose of the previous fixed step, for render interpolation
    private Vector3 _prevPosition;
    private float _prevHeading;

    // Input
    private InputAction _steerAction;
    private InputAction _gasAction;
    private InputAction _brakeAction;
    private InputAction _resetAction;
    private bool _resetQueued;

    /// <summary>
    /// Velocity change of the last fixed step in the truck's own frame
    /// (x = right, y = up, z = forward), in m/s. y is always 0 for now.
    /// </summary>
    public Vector3 VelocityDeltaLocal { get; private set; }

    /// <summary>Speed along the truck's heading in m/s (never negative).</summary>
    public float ForwardSpeed => _forward;

    /// <summary>Raised when a reset is performed.</summary>
    public event System.Action OnReset;

    /// <summary>Replaces the road the truck drives on (story 002 supplies curved roads).</summary>
    public void SetRoad(IRoadSurface road) => _road = road;

    private void Awake()
    {
        if (_tuning == null)
        {
            Debug.LogError("TruckController: no TruckTuning asset assigned. Assign Assets/Data/TruckTuning.asset, or rerun PizzaRush > Build Driving Test Scene.", this);
            enabled = false;
            return;
        }

        _road = _roadSource as IRoadSurface;
        if (_road == null) _road = gameObject.AddComponent<StraightRoadSurface>();

        _position = transform.position;
        _heading = transform.eulerAngles.y * Mathf.Deg2Rad;
        _prevPosition = _position;
        _prevHeading = _heading;

        _steerAction = new InputAction("Steer", InputActionType.Value);
        _steerAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        _steerAction.AddBinding("<Gamepad>/leftStick/x", processors: "axisDeadzone");

        _gasAction = new InputAction("Gas", InputActionType.Value);
        _gasAction.AddBinding("<Keyboard>/upArrow");
        _gasAction.AddBinding("<Gamepad>/rightTrigger");

        _brakeAction = new InputAction("Brake", InputActionType.Value);
        _brakeAction.AddBinding("<Keyboard>/downArrow");
        _brakeAction.AddBinding("<Gamepad>/leftTrigger");

        _resetAction = new InputAction("Reset", InputActionType.Button);
        _resetAction.AddBinding("<Keyboard>/backspace");
        _resetAction.AddBinding("<Gamepad>/buttonNorth");
        // Latched so a tap shorter than one fixed step is not lost
        _resetAction.performed += _ => _resetQueued = true;
    }

    private void OnEnable()
    {
        _steerAction.Enable();
        _gasAction.Enable();
        _brakeAction.Enable();
        _resetAction.Enable();
    }

    private void OnDisable()
    {
        _steerAction.Disable();
        _gasAction.Disable();
        _brakeAction.Disable();
        _resetAction.Disable();
    }

    private void OnDestroy()
    {
        _steerAction.Dispose();
        _gasAction.Dispose();
        _brakeAction.Dispose();
        _resetAction.Dispose();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float steerInput = Mathf.Clamp(_steerAction.ReadValue<float>(), -1f, 1f);
        float gas = Mathf.Clamp01(_gasAction.ReadValue<float>());
        float brake = Mathf.Clamp01(_brakeAction.ReadValue<float>());

        _prevPosition = _position;
        _prevHeading = _heading;
        Vector3 prevVelocity = WorldVelocity();

        Step(dt, steerInput, gas, brake);

        if (_resetQueued)
        {
            _resetQueued = false;
            if (_resetCooldownLeft <= 0f) ResetToRoad();
        }

        // Velocity change expressed in the truck's current frame
        Vector3 dv = WorldVelocity() - prevVelocity;
        VelocityDeltaLocal = new Vector3(Vector3.Dot(dv, Right(_heading)), 0f, Vector3.Dot(dv, Forward(_heading)));
    }

    private void Update()
    {
        // Render the pose between the last two fixed steps
        float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        transform.position = Vector3.Lerp(_prevPosition, _position, t);
        float yawDeg = Mathf.LerpAngle(_prevHeading * Mathf.Rad2Deg, _heading * Mathf.Rad2Deg, t);
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
    }

    private void Step(float dt, float steerInput, float gas, float brake)
    {
        TruckTuning k = _tuning;
        bool off = Mathf.Abs(_position.x - _road.CenterX(_position.z)) > _road.HalfWidth - k.asphaltEdgeMargin;
        float vmax = off ? k.offroadMax : k.maxSpeed;

        float vf = _forward;
        float vl = _lateral;

        if (gas > 0f && vf < vmax)
            vf += k.accel * gas * dt * (1f - 0.7f * (vf / vmax) * (vf / vmax));
        if (brake > 0f) vf -= k.brake * brake * dt;
        vf -= k.coastDrag * dt;
        if (vf > vmax) vf -= (off ? k.overSpeedDragOffroad : k.overSpeedDragRoad) * dt;
        if (vf < 0f) vf = 0f;

        float target = steerInput * k.steerMax / (1f + vf / k.steerFalloff);
        _steer += Mathf.Clamp(target - _steer, -k.steerRate * dt, k.steerRate * dt);

        float yaw = vf * Mathf.Tan(_steer) / k.wheelbase;
        float lim = k.gripMax / Mathf.Max(vf, 1f);
        yaw = Mathf.Clamp(yaw, -lim, lim);
        _heading += yaw * dt;

        float roadHeading = RoadHeading(_position.z);
        _heading = Mathf.Clamp(_heading, roadHeading - k.headingClamp, roadHeading + k.headingClamp);

        vl *= Mathf.Exp(-k.grip * dt);

        _forward = vf;
        _lateral = vl;
        _position += WorldVelocity() * dt;
        _resetCooldownLeft = Mathf.Max(0f, _resetCooldownLeft - dt);
    }

    private void ResetToRoad()
    {
        TruckTuning k = _tuning;
        _position.x = _road.CenterX(_position.z);
        _heading = RoadHeading(_position.z);
        _forward *= k.resetSpeedFactor;
        _lateral = 0f;
        _steer = 0f;
        _resetCooldownLeft = k.resetCooldown;
        // Teleport: do not interpolate across the jump
        _prevPosition = _position;
        _prevHeading = _heading;
        OnReset?.Invoke();
    }

    private Vector3 WorldVelocity() => Forward(_heading) * _forward + Right(_heading) * _lateral;

    private static Vector3 Forward(float heading) => new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));

    private static Vector3 Right(float heading) => new Vector3(Mathf.Cos(heading), 0f, -Mathf.Sin(heading));

    /// <summary>Road heading at z from the centre line (finite difference over 1 m).</summary>
    private float RoadHeading(float z) => Mathf.Atan(_road.CenterX(z + 1f) - _road.CenterX(z));
}
