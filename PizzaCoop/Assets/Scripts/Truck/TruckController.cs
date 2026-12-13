using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Arcade bicycle-model truck. Implements story-001 (design/game-brief.md, MVP feature 2),
/// ported from driveStep() in prototypes/pizza-rush-2/index.html, plus the vertical motion,
/// oil and crash hooks of story-002.
/// Simulated on the fixed step in its own state (no Rigidbody); the transform is
/// interpolated between fixed steps so it renders smoothly at any frame rate.
/// Axes: +Z forward, +X right, heading is clockwise from +Z seen from above, so
/// positive steer turns right.
/// </summary>
public class TruckController : MonoBehaviour
{
    // Longest frame step the visual springs integrate in one go (numerical stability, not a gameplay value)
    private const float MaxVisualStep = 1f / 30f;

    [SerializeField] private TruckTuning _tuning;
    [Tooltip("A component implementing IRoadSurface. Left empty, a straight road is added.")]
    [SerializeField] private MonoBehaviour _roadSource;

    [Header("Input (Driver map of Assets/Input/PizzaRushControls)")]
    [Tooltip("Axis -1..1: steer left / right.")]
    [SerializeField] private InputActionReference _steerAction;
    [Tooltip("Axis 0..1: throttle.")]
    [SerializeField] private InputActionReference _gasAction;
    [Tooltip("Axis 0..1: brake.")]
    [SerializeField] private InputActionReference _brakeAction;
    [Tooltip("Button: put the truck back on the road.")]
    [SerializeField] private InputActionReference _resetAction;

    [Header("Crashes (story 006)")]
    [Tooltip("Crash tuning: penalty, launch roll, squash. Assets/Data/CrashTuning.asset.")]
    [SerializeField] private CrashTuning _crash;

    private IRoadSurface _road;

    // Simulation state (world frame); _position.y is the height of the driving surface under the truck
    private Vector3 _position;
    private float _heading;   // rad
    private float _forward;   // m/s along the heading
    private float _lateral;   // m/s to the right of the heading
    private float _steer;     // rad, current wheel angle
    private float _resetCooldownLeft;

    // Vertical state: flight and the body on its springs
    private float _verticalSpeed;
    private bool _airborne;
    private float _body;      // m, body offset on the springs
    private float _bodySpeed; // m/s
    private float _oilLeft;   // s of low grip left
    private float _spin;      // rad/s added to the yaw, fades away
    private float _prevFloor; // floor height (surface + body) of the previous step
    private float _prevFloorSpeed;

    // Pose of the previous fixed step, for render interpolation
    private Vector3 _prevPosition;
    private float _prevHeading;

    // Latched so a reset tap shorter than one fixed step is not lost
    private bool _resetQueued;

    // Crash state: the driver's penalty (fixed step) and the visual roll, squash and wobble (frame)
    private float _penaltySeverity;
    private float _penaltyLeft;
    private float _penaltyTotal;
    private float _pullSide = 1f;
    private float _rollAngle;       // deg
    private float _rollRate;        // deg/s while a launched truck is in the air
    private float _squash;          // share of the size, positive = squashed along the hit axis
    private float _squashSpeed;
    private bool _squashAlongZ = true;
    private float _wobbleTime;
    private Vector3 _baseScale;

    /// <summary>
    /// Velocity change of the last fixed step in the truck's own frame
    /// (x = right, y = up, z = forward), in m/s. Includes everything done to the truck in that
    /// step (hazards, crashes, ramps); y is the change of the floor's vertical speed (surface plus body springs).
    /// Story 005 passes this to the kitchen.
    /// </summary>
    public Vector3 VelocityDeltaLocal { get; private set; }

    /// <summary>Speed along the truck's heading in m/s: negative while reversing (story 007).</summary>
    public float ForwardSpeed => _forward;

    /// <summary>Top speed on asphalt in m/s (from the tuning).</summary>
    public float TopSpeed => _tuning.maxSpeed;

    /// <summary>Sideways speed to the right of the heading in m/s.</summary>
    public float LateralSpeed => _lateral;

    /// <summary>World position of the truck's origin (y is the road surface height).</summary>
    public Vector3 Position => _position;

    /// <summary>World position at the start of the last fixed step.</summary>
    public Vector3 PreviousPosition => _prevPosition;

    /// <summary>Heading in radians, clockwise from +Z.</summary>
    public float Heading { get => _heading; set => _heading = value; }

    /// <summary>World velocity on the ground plane (y = 0). Setting it re-splits it into forward and sideways speed.</summary>
    public Vector3 Velocity
    {
        get => WorldVelocity();
        set { _forward = Vector3.Dot(value, Forward(_heading)); _lateral = Vector3.Dot(value, Right(_heading)); }
    }

    /// <summary>Height of the cabin floor: road surface plus the body on its springs, in metres.</summary>
    public float FloorHeight => _position.y + _body;

    /// <summary>True while the truck is in the air after a ramp.</summary>
    public bool IsAirborne => _airborne;

    /// <summary>True while the truck is off the asphalt (gravel, sidewalk or grass).</summary>
    public bool IsOffRoad { get; private set; }

    /// <summary>When true the truck ignores the driver: no steering or gas, full brake (the run is over).</summary>
    public bool ControlLocked { get; set; }

    /// <summary>Strength 0..1 of the driver's crash penalty now: the severity of the last hard crash, fading to 0.</summary>
    public float PenaltyLevel => _penaltyTotal > 0f ? _penaltySeverity * Mathf.Clamp01(_penaltyLeft / _penaltyTotal) : 0f;

    /// <summary>Yaw of the rendered pose in degrees (the heading without roll or pitch), for cameras.</summary>
    public float RenderYaw { get; private set; }

    /// <summary>Raised when a reset is performed.</summary>
    public event System.Action OnReset;

    /// <summary>Raised when a crash hits the truck (not for soft contacts), after the impulse is applied.</summary>
    public event System.Action<TruckHit> OnHit;

    /// <summary>
    /// Raised at the end of every fixed step, after the truck has moved and before the step's velocity
    /// change is measured, so whatever a listener does to the truck (kicks, pushes, crashes) lands in
    /// <see cref="VelocityDeltaLocal"/> of the same step. Argument is the step length.
    /// </summary>
    public event System.Action<float> OnStepped;

    /// <summary>Replaces the road the truck drives on.</summary>
    public void SetRoad(IRoadSurface road) => _road = road;

    /// <summary>Kicks the body springs upward by this speed (m/s). Ignored in the air.</summary>
    public void Kick(float speed)
    {
        if (!_airborne) _bodySpeed += speed;
    }

    /// <summary>Adds a spin to the yaw rate (rad/s); it fades away on its own.</summary>
    public void AddSpin(float yawRate) => _spin += yawRate;

    /// <summary>Puts the tyres on oil for this many seconds (grip and steering drop).</summary>
    public void SetOil(float seconds) => _oilLeft = Mathf.Max(_oilLeft, seconds);

    /// <summary>Sets forward and sideways (right) speed directly, in m/s.</summary>
    public void SetLocalVelocity(float forward, float lateral)
    {
        _forward = forward;
        _lateral = lateral;
    }

    /// <summary>Moves the truck by an offset in metres (pushing it out of something).</summary>
    public void Shift(Vector3 offset) => _position += new Vector3(offset.x, 0f, offset.z);

    /// <summary>
    /// Applies a collision to the truck through the same state the hazards use (speed, spin, body kick, air),
    /// so it shows up in <see cref="VelocityDeltaLocal"/> and the kitchen feels it. A crash also starts the
    /// driver's penalty, may launch the truck with a roll, and raises <see cref="OnHit"/>.
    /// </summary>
    public void ApplyImpulse(TruckHit hit)
    {
        Velocity += new Vector3(hit.DeltaVelocity.x, 0f, hit.DeltaVelocity.z);
        AddSpin(hit.Spin);
        if (!hit.IsCrash) return;

        CrashTuning c = _crash;
        Kick(c.bodyKickBase + new Vector2(hit.DeltaVelocity.x, hit.DeltaVelocity.z).magnitude * c.bodyKickPerSpeed);

        if (hit.LaunchSpeed > 0f && !_airborne)
        {
            _airborne = true;
            _verticalSpeed = hit.LaunchSpeed;
            // Roll away from the side that was hit; the total roll lands upright after the flight time
            float airTime = 2f * hit.LaunchSpeed / _tuning.gravity;
            Vector3 local = Quaternion.Euler(0f, -_heading * Mathf.Rad2Deg, 0f) * (hit.Point - _position);
            _rollRate = (local.x >= 0f ? 1f : -1f) * c.launchRollTurns * 360f / airTime;
        }

        if (hit.Severity >= PenaltyLevel)
        {
            _penaltySeverity = hit.Severity;
            _penaltyTotal = Mathf.Lerp(c.penaltyMinSeconds, c.penaltyMaxSeconds, hit.Severity);
            _penaltyLeft = _penaltyTotal;
            _pullSide = Mathf.Abs(hit.Spin) > c.penaltyPullSpinMin ? Mathf.Sign(hit.Spin) : -_pullSide;
        }

        // Squash along the axis the truck was hit on
        Vector3 hitLocal = Quaternion.Euler(0f, -_heading * Mathf.Rad2Deg, 0f) * hit.DeltaVelocity;
        _squashAlongZ = Mathf.Abs(hitLocal.z) >= Mathf.Abs(hitLocal.x);
        _squashSpeed += c.Strength(hit.Severity) * c.squashAmount * Mathf.Sqrt(c.squashStiffness);

        OnHit?.Invoke(hit);
    }

    private void Awake()
    {
        _road = _roadSource as IRoadSurface;
        if (_tuning == null || _crash == null || _road == null || _steerAction == null || _gasAction == null || _brakeAction == null || _resetAction == null)
        {
            Debug.LogError("TruckController: TruckTuning, CrashTuning, the road (a component implementing IRoadSurface, e.g. the Road or Route prefab) or an input action is not assigned. Use the Truck prefab (Assets/Prefabs/Truck.prefab) and link its road in the scene.", this);
            enabled = false;
            return;
        }

        _baseScale = transform.localScale;
        _position = transform.position;
        _heading = transform.eulerAngles.y * Mathf.Deg2Rad;
        _prevPosition = _position;
        _prevHeading = _heading;
        _prevFloor = _position.y;
    }

    // The actions belong to the input asset: enable and disable them, never dispose them
    private void OnEnable()
    {
        _steerAction.action.Enable();
        _gasAction.action.Enable();
        _brakeAction.action.Enable();
        _resetAction.action.Enable();
        _resetAction.action.performed += QueueReset;
    }

    private void OnDisable()
    {
        _resetAction.action.performed -= QueueReset;
        _steerAction.action.Disable();
        _gasAction.action.Disable();
        _brakeAction.action.Disable();
        _resetAction.action.Disable();
    }

    private void QueueReset(InputAction.CallbackContext _) => _resetQueued = true;

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float steerInput = Mathf.Clamp(_steerAction.action.ReadValue<float>(), -1f, 1f);
        float gas = Mathf.Clamp01(_gasAction.action.ReadValue<float>());
        float brake = Mathf.Clamp01(_brakeAction.action.ReadValue<float>());
        if (ControlLocked) { steerInput = 0f; gas = 0f; brake = 1f; }

        _prevPosition = _position;
        _prevHeading = _heading;
        Vector3 prevVelocity = WorldVelocity();

        Step(dt, steerInput, gas, brake);

        if (_resetQueued)
        {
            _resetQueued = false;
            if (_resetCooldownLeft <= 0f && !ControlLocked) ResetToRoad();
        }

        OnStepped?.Invoke(dt);

        // Velocity change expressed in the truck's current frame
        Vector3 dv = WorldVelocity() - prevVelocity;
        float floor = FloorHeight;
        float floorSpeed = (floor - _prevFloor) / dt;
        VelocityDeltaLocal = new Vector3(Vector3.Dot(dv, Right(_heading)), floorSpeed - _prevFloorSpeed, Vector3.Dot(dv, Forward(_heading)));
        _prevFloor = floor;
        _prevFloorSpeed = floorSpeed;
    }

    private void Update()
    {
        // Render the pose between the last two fixed steps
        float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        Vector3 pose = Vector3.Lerp(_prevPosition, _position, t);
        pose.y += _body;
        float yawDeg = Mathf.LerpAngle(_prevHeading * Mathf.Rad2Deg, _heading * Mathf.Rad2Deg, t);
        RenderYaw = yawDeg;

        // Crash visuals: roll of a launch (a leftover settles after landing), wobble of the penalty, squash and stretch
        float dt = Mathf.Min(Time.deltaTime, MaxVisualStep);
        CrashTuning c = _crash;
        if (_rollRate != 0f)
        {
            if (_airborne) _rollAngle += _rollRate * dt;
            else
            {
                _rollRate = 0f;
                _rollAngle = Mathf.DeltaAngle(0f, _rollAngle);
            }
        }
        else _rollAngle *= Mathf.Exp(-c.rollSettle * dt);

        _wobbleTime += dt;
        float wobble = PenaltyLevel * c.penaltyWobbleDegrees * Mathf.Sin(_wobbleTime * c.penaltyWobbleHz * 2f * Mathf.PI);
        _squashSpeed += (-c.squashStiffness * _squash - c.squashDamping * _squashSpeed) * dt;
        _squash += _squashSpeed * dt;

        float along = 1f - _squash, across = 1f + _squash * 0.5f;
        transform.localScale = Vector3.Scale(_baseScale, _squashAlongZ ? new Vector3(across, across, along) : new Vector3(along, across, across));
        pose.y += c.rollLift * Mathf.Abs(Mathf.Sin(_rollAngle * Mathf.Deg2Rad));
        transform.position = pose;
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(0f, 0f, _rollAngle + wobble);
    }

    private void Step(float dt, float steerInput, float gas, float brake)
    {
        TruckTuning k = _tuning;
        SurfaceKind ground = _road.KindAt(Ground(_position), k.asphaltEdgeMargin);
        IsOffRoad = ground != SurfaceKind.Asphalt;
        bool off = IsOffRoad;

        // A recent crash costs top speed and pulls the steering to one side, fading out
        float penalty = PenaltyLevel;
        _penaltyLeft = Mathf.Max(0f, _penaltyLeft - dt);
        float vmax = (off ? k.offroadMax * _road.OffroadSpeedScale(ground) : k.maxSpeed) * (1f - _crash.penaltyTopSpeedLoss * penalty);

        float vf = _forward;
        float vl = _lateral;

        // No throttle, brake or drag in the air. The brake slows a rolling truck and reverses a stopped one;
        // the gas brakes a truck rolling backward first. A locked truck (run over) never reverses.
        bool canReverse = !ControlLocked;
        float vmaxReverse = Mathf.Min(k.reverseMaxSpeed, vmax);
        if (!_airborne)
        {
            if (gas > 0f && vf < 0f) vf += k.brake * gas * dt;
            else if (gas > 0f && vf < vmax)
                vf += k.accel * gas * dt * (1f - k.throttleFade * (vf / vmax) * (vf / vmax));
            if (brake > 0f)
            {
                if (vf > k.reverseEngageSpeed || !canReverse) vf -= k.brake * brake * dt;
                else if (vf > -vmaxReverse) vf = Mathf.Max(vf - k.reverseAccel * brake * dt, -vmaxReverse);
            }
            vf = Mathf.MoveTowards(vf, 0f, k.coastDrag * dt);
            if (vf > vmax) vf -= (off ? k.overSpeedDragOffroad : k.overSpeedDragRoad) * dt;
            else if (vf < -vmaxReverse) vf += (off ? k.overSpeedDragOffroad : k.overSpeedDragRoad) * dt;
            if (!canReverse && vf < 0f) vf = 0f;
        }

        float target = steerInput * k.steerMax / (1f + Mathf.Abs(vf) / k.steerFalloff);
        _steer += Mathf.Clamp(target - _steer, -k.steerRate * dt, k.steerRate * dt);

        _oilLeft = Mathf.Max(0f, _oilLeft - dt);
        float yaw = vf * Mathf.Tan(_steer + _pullSide * penalty * _crash.penaltyPullAngle) / k.wheelbase;
        float lim = k.gripMax / Mathf.Max(Mathf.Abs(vf), 1f);
        yaw = Mathf.Clamp(yaw, -lim, lim);
        if (_oilLeft > 0f) yaw *= k.oilSteerFactor;
        if (_airborne) yaw *= k.airSteerFactor;
        _heading += (yaw + _spin) * dt;
        _spin *= Mathf.Exp(-k.spinDecay * dt);

        // Fast and turning: the truck's momentum is left behind as the nose swings round, so it slides sideways
        float drift = Mathf.Clamp01((vf - k.driftMinSpeed) / Mathf.Max(0.01f, k.maxSpeed - k.driftMinSpeed));
        if (!_airborne) vl -= vf * yaw * dt * k.driftSlip * drift;

        // Only a road with a centre line holds the heading; the city does not
        if (_road.TryGetGuideHeading(Ground(_position), out float roadHeading))
            _heading = Mathf.Clamp(_heading, roadHeading - k.headingClamp, roadHeading + k.headingClamp);

        // The faster it goes the less the tyres bite, so a slide lasts longer at speed
        if (!_airborne) vl *= Mathf.Exp(-(_oilLeft > 0f ? k.oilGrip : Mathf.Lerp(k.grip, k.driftGrip, drift)) * dt);

        _forward = vf;
        _lateral = vl;
        Vector2 before = Ground(_position);
        _position += WorldVelocity() * dt;
        _resetCooldownLeft = Mathf.Max(0f, _resetCooldownLeft - dt);

        StepVertical(dt, before, vf);
    }

    // Ramps, flight, landing; the body rides a spring
    private void StepVertical(float dt, Vector2 before, float vf)
    {
        TruckTuning k = _tuning;
        Vector2 now = Ground(_position);
        float surfaceNow = _road.HeightAt(now);
        float surfaceBefore = _road.HeightAt(before);
        if (!_airborne)
        {
            Vector2 ahead = new Vector2(Mathf.Sin(_heading), Mathf.Cos(_heading));
            if (surfaceBefore - surfaceNow > k.launchMinDrop && Vector2.Dot(now - before, ahead) > 0f)
            {
                float climbPerMetre = surfaceBefore - _road.HeightAt(before - ahead);
                _airborne = true;
                _verticalSpeed = vf * k.rampLaunch + vf * climbPerMetre;
                _position.y = surfaceBefore;
            }
            else _position.y = surfaceNow;
        }
        if (_airborne)
        {
            _verticalSpeed -= k.gravity * dt;
            _position.y += _verticalSpeed * dt;
            if (_position.y <= surfaceNow)
            {
                _bodySpeed += _verticalSpeed * k.landingKick;
                _position.y = surfaceNow;
                _verticalSpeed = 0f;
                _airborne = false;
            }
        }
        _bodySpeed += (-k.suspensionK * _body - k.suspensionC * _bodySpeed) * dt;
        _body = Mathf.Clamp(_body + _bodySpeed * dt, k.bodyMin, k.bodyMax);
    }

    private void ResetToRoad()
    {
        TruckTuning k = _tuning;
        _road.NearestRoad(Ground(_position), out Vector2 point, out float roadHeading);
        _position = new Vector3(point.x, _road.HeightAt(point), point.y);
        _heading = roadHeading;
        _forward = Mathf.Max(0f, _forward) * k.resetSpeedFactor;
        _lateral = 0f;
        _steer = 0f;
        _spin = 0f;
        _airborne = false;
        _verticalSpeed = 0f;
        _penaltySeverity = 0f;
        _penaltyLeft = 0f;
        _penaltyTotal = 0f;
        _rollAngle = 0f;
        _rollRate = 0f;
        _squash = 0f;
        _squashSpeed = 0f;
        _resetCooldownLeft = k.resetCooldown;
        // Teleport: do not interpolate across the jump, and do not count it as a vertical jolt
        _prevPosition = _position;
        _prevHeading = _heading;
        _prevFloor = FloorHeight;
        _prevFloorSpeed = 0f;
        OnReset?.Invoke();
    }

    private Vector3 WorldVelocity() => Forward(_heading) * _forward + Right(_heading) * _lateral;

    private static Vector3 Forward(float heading) => new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));

    private static Vector3 Right(float heading) => new Vector3(Mathf.Cos(heading), 0f, -Mathf.Sin(heading));

    private static Vector2 Ground(Vector3 position) => new Vector2(position.x, position.z);
}
