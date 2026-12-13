using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>How a landing after a flight went (story 009): clean fills the Rush meter, bad is a crash, anything else is neutral.</summary>
public enum LandingKind { Neutral, Clean, Bad }

/// <summary>
/// Arcade bicycle-model truck. Implements story-001 (design/game-brief.md, MVP feature 2),
/// ported from driveStep() in prototypes/pizza-rush-2/index.html, plus the vertical motion,
/// oil and crash hooks of story-002.
/// Simulated on the fixed step in its own state (no Rigidbody); the transform is
/// interpolated between fixed steps so it renders smoothly at any frame rate.
/// Axes: +Z forward, +X right, heading is clockwise from +Z seen from above, so
/// positive steer turns right.
/// Story 009 adds the nervous handling on top (values in <see cref="HandlingTuning"/>): spring steering, handbrake
/// drift, oven-turbo boost, brake weight, air tilt and landings, and impulses for the cook.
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
    [Tooltip("Button, held: the handbrake (story 009).")]
    [SerializeField] private InputActionReference _handbrakeAction;
    [Tooltip("Button, held: spend the Rush meter on the oven-turbo boost (story 009).")]
    [SerializeField] private InputActionReference _boostAction;

    [Header("Handling (story 009)")]
    [Tooltip("Handling profiles and every nervous-handling value. Assets/Data/HandlingTuning.asset.")]
    [SerializeField] private HandlingTuning _handling;
    [Tooltip("The Rush meter on this truck.")]
    [SerializeField] private RushMeter _rush;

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

    // Nervous handling state (story 009)
    private bool _crashSpin;       // the spin comes from a crash: it fades at the crash rate
    private float _steerSpeed;      // rad/s, wheel angle speed of the steering spring
    private bool _handbrakeOn;
    private float _brakeDrift;      // 0..1, how far the brake-and-steer slide has built
    private float _driftSide = 1f;  // +1: the rear kicks out as the nose turns right
    private float _whipLeft;        // s left of the lateral whip after a release
    private float _recoverLeft;     // s left of the hard grip after a drift ends
    private bool _boosting;
    private bool _boostWasHeld;
    private float _brakeHeld;       // s the brake has been held at speed
    private bool _slamDone;
    private float _airPitch;        // deg, driver's tilt in the air (positive = nose down)
    private float _airRoll;         // deg, driver's tilt in the air (same sense as the body roll)
    private float _yawRateNow;      // rad/s, steering yaw plus spin of the last step
    private float _accelForward;    // m/s^2 along the heading in the last step, impulses included
    private float _roll, _rollSpeed;    // deg and deg/s of the body's cornering roll
    private float _pitch, _pitchSpeed;  // deg and deg/s of the body's pitch (positive = nose down)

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

    /// <summary>Current steering (front wheel) angle in radians; positive turns right. The wheel animation (story 010) shows it.</summary>
    public float SteerAngle => _steer;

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

    /// <summary>Angle in radians between the nose and the direction of travel (positive: travelling to the right of the nose).</summary>
    public float SlipAngle => Mathf.Atan2(_lateral, Mathf.Max(_forward, 1f));

    /// <summary>True while the truck slides sideways on the ground fast enough to count as drifting.</summary>
    public bool IsDrifting => _handling != null && !_airborne && _forward > _handling.handbrakeMinSpeed && Mathf.Abs(SlipAngle) > _handling.driftMinSlip;

    /// <summary>True while the oven-turbo boost is on.</summary>
    public bool IsBoosting => _boosting;

    /// <summary>True while the handbrake holds the truck in a drift.</summary>
    public bool IsHandbrakeOn => _handbrakeOn;

    /// <summary>Raised when the boost button is freshly pressed with too little Rush: the HUD tells the driver.</summary>
    public event System.Action OnBoostDenied;

    /// <summary>Raised when the truck lands after a flight, with how clean it was (story 009).</summary>
    public event System.Action<LandingKind> OnLanded;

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
        CrashTuning c = _crash;
        Velocity += new Vector3(hit.DeltaVelocity.x, 0f, hit.DeltaVelocity.z);
        AddSpin(hit.IsCrash ? Mathf.Clamp(hit.Spin, -c.crashSpinMax, c.crashSpinMax) : hit.Spin);
        if (!hit.IsCrash) return;
        _boosting = false;
        _crashSpin = true;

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
        if (_tuning == null || _crash == null || _road == null || _steerAction == null || _gasAction == null || _brakeAction == null || _resetAction == null
            || _handbrakeAction == null || _boostAction == null || _handling == null || _rush == null)
        {
            Debug.LogError("TruckController: TruckTuning, CrashTuning, HandlingTuning, the RushMeter, the road (a component implementing IRoadSurface, e.g. the Road or Route prefab) or an input action is not assigned. Use the Truck prefab (Assets/Prefabs/Truck.prefab) and link its road in the scene.", this);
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
        _handbrakeAction.action.Enable();
        _boostAction.action.Enable();
        _resetAction.action.performed += QueueReset;
    }

    private void OnDisable()
    {
        _resetAction.action.performed -= QueueReset;
        _steerAction.action.Disable();
        _gasAction.action.Disable();
        _brakeAction.action.Disable();
        _resetAction.action.Disable();
        _handbrakeAction.action.Disable();
        _boostAction.action.Disable();
    }

    private void QueueReset(InputAction.CallbackContext _) => _resetQueued = true;

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float steerInput = Mathf.Clamp(_steerAction.action.ReadValue<float>(), -1f, 1f);
        float gas = Mathf.Clamp01(_gasAction.action.ReadValue<float>());
        float brake = Mathf.Clamp01(_brakeAction.action.ReadValue<float>());
        bool handbrake = _handbrakeAction.action.IsPressed();
        bool boost = _boostAction.action.IsPressed();
        if (ControlLocked) { steerInput = 0f; gas = 0f; brake = 1f; handbrake = false; boost = false; }

        _prevPosition = _position;
        _prevHeading = _heading;
        Vector3 prevVelocity = WorldVelocity();

        Step(dt, steerInput, gas, brake, handbrake, boost);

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
        _accelForward = VelocityDeltaLocal.z / dt;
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

        // Body roll on corners (leans outward) and pitch from braking (nose dips) on damped springs
        HandlingProfile p = _handling.Active;
        float w = 2f * Mathf.PI * p.bodySpringHz;
        float rollTarget = _airborne ? 0f : Mathf.Clamp(_yawRateNow * _forward * p.rollPerAccel, -p.rollMax, p.rollMax);
        float pitchTarget = _airborne ? 0f : Mathf.Clamp(-_accelForward * p.pitchPerAccel, -p.pitchMax, p.pitchMax);
        _rollSpeed += (w * w * (rollTarget - _roll) - 2f * p.bodySpringDamping * w * _rollSpeed) * dt;
        _roll += _rollSpeed * dt;
        _pitchSpeed += (w * w * (pitchTarget - _pitch) - 2f * p.bodySpringDamping * w * _pitchSpeed) * dt;
        _pitch += _pitchSpeed * dt;

        transform.position = pose;
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(_pitch + _airPitch, 0f, _roll + _airRoll + _rollAngle + wobble);
    }

    private void Step(float dt, float steerInput, float gas, float brake, bool handbrakeHeld, bool boostHeld)
    {
        TruckTuning k = _tuning;
        HandlingTuning hd = _handling;
        HandlingProfile p = hd.Active;
        bool extras = hd.Extras;
        SurfaceKind ground = _road.KindAt(Ground(_position), k.asphaltEdgeMargin);
        IsOffRoad = ground != SurfaceKind.Asphalt;
        bool off = IsOffRoad;

        // A recent crash costs top speed and pulls the steering to one side, fading out
        float penalty = PenaltyLevel;
        _penaltyLeft = Mathf.Max(0f, _penaltyLeft - dt);
        float vmax = (off ? k.offroadMax * _road.OffroadSpeedScale(ground) : k.maxSpeed) * (1f - _crash.penaltyTopSpeedLoss * penalty);

        float vf = _forward;
        float vl = _lateral;
        float speedShare = Mathf.Abs(vf) / k.maxSpeed;

        // Oven turbo: starts on a fresh press with enough Rush, runs while held and while the meter lasts
        if (extras && boostHeld)
        {
            if (!_boosting && !_boostWasHeld && _rush.CanBoost)
            {
                _boosting = true;
                vf += hd.boostStartImpulse;   // the cook feels the kick
            }
            else if (!_boosting && !_boostWasHeld) OnBoostDenied?.Invoke();
            if (_boosting && !_rush.Spend(hd.boostDrainPerSecond * dt)) _boosting = false;
        }
        else _boosting = false;
        _boostWasHeld = boostHeld;
        if (_boosting) vmax *= hd.boostTopSpeedFactor;

        // Handbrake: pulling it kicks the rear out toward the steering side, releasing it snaps the nose back
        bool hb = extras && handbrakeHeld && !_airborne && vf > hd.handbrakeMinSpeed;
        float slip = Mathf.Atan2(vl, Mathf.Max(vf, 1f));
        if (hb && !_handbrakeOn)
        {
            if (Mathf.Abs(steerInput) > hd.tapMinSteer) _driftSide = Mathf.Sign(steerInput);
            _spin += _driftSide * hd.handbrakeKickSpin;
            vl += _driftSide * hd.driftEntryImpulse * speedShare;   // the cook feels the drift start
        }
        else if (!hb && _handbrakeOn && Mathf.Abs(slip) > hd.releaseMinSlip)
        {
            _spin += slip * hd.releaseWhipRate;
            _whipLeft = hd.releaseWhipSeconds;
            _recoverLeft = hd.recoverSeconds;
            vl += Mathf.Sign(slip) * hd.snapBackImpulse * speedShare * Mathf.Clamp01(Mathf.Abs(slip) / hd.handbrakeAngle);   // the cook feels the snap
        }
        _handbrakeOn = hb;
        _whipLeft = Mathf.Max(0f, _whipLeft - dt);

        // Brake drift: braking while steering hard at speed lets the rear slip, gently; it builds, and fades with no whip.
        // Once it is going, gas keeps it going too, so it can be held with throttle and counter-steer.
        bool braking = brake >= hd.brakePressedInput;
        bool turning = Mathf.Abs(steerInput) >= hd.brakeDriftSteer;
        bool sliding = _brakeDrift > 0.5f;
        bool brakeDriftWanted = extras && !hb && !_airborne
            && (sliding ? vf >= hd.brakeDriftMinSpeed * 0.7f && Mathf.Abs(steerInput) >= hd.brakeDriftSustainSteer && braking
                        : vf >= hd.brakeDriftMinSpeed && braking && turning);
        float wasBrakeDrift = _brakeDrift;
        if (!brakeDriftWanted && _brakeDrift > 0.5f) _recoverLeft = hd.recoverSeconds;
        _recoverLeft = Mathf.Max(0f, _recoverLeft - dt);
        _brakeDrift = Mathf.Clamp01(_brakeDrift + (brakeDriftWanted ? hd.brakeDriftBuildRate : -hd.brakeDriftReleaseRate) * dt);
        if (brakeDriftWanted && wasBrakeDrift <= 0f && turning) _driftSide = Mathf.Sign(steerInput);
        if (wasBrakeDrift <= 0.5f && _brakeDrift > 0.5f)
        {
            _spin += _driftSide * hd.brakeDriftKickSpin;
            vl += _driftSide * hd.brakeDriftEntryImpulse * speedShare;   // the cook feels the slide start
        }

        // Brake weight: held long enough at speed it is a slam (the load is thrown forward), a short tap pitches the nose into the corner
        if (extras && !_airborne)
        {
            bool pressed = brake >= hd.brakePressedInput && vf > k.reverseEngageSpeed;
            if (pressed)
            {
                _brakeHeld += dt;
                if (!_slamDone && _brakeHeld >= hd.slamHoldSeconds && speedShare >= hd.brakeMinSpeedFraction && !(turning && _brakeDrift > 0f))
                {
                    _slamDone = true;
                    vf -= hd.brakeSlamImpulse * speedShare;
                    _pitchSpeed += hd.pitchKick;
                }
            }
            else
            {
                if (_brakeHeld > 0f && _brakeHeld < hd.slamHoldSeconds && speedShare >= hd.brakeMinSpeedFraction)
                {
                    _pitchSpeed += hd.pitchKick;
                    if (Mathf.Abs(steerInput) >= hd.tapMinSteer) _spin += Mathf.Sign(steerInput) * hd.tapTurnSpin * speedShare;
                }
                _brakeHeld = 0f;
                _slamDone = false;
            }
        }

        // No throttle, brake or drag in the air. The brake slows a rolling truck and reverses a stopped one;
        // the gas brakes a truck rolling backward first. A locked truck (run over) never reverses.
        bool canReverse = !ControlLocked;
        float vmaxReverse = Mathf.Min(k.reverseMaxSpeed, vmax);
        if (!_airborne)
        {
            if (gas > 0f && vf < 0f) vf += k.brake * gas * dt;
            else if (gas > 0f && vf < vmax)
                vf += k.accel * gas * dt * (1f - k.throttleFade * (vf / vmax) * (vf / vmax));
            if (_boosting && vf < vmax) vf += hd.boostAccel * dt;
            if (brake > 0f)
            {
                if (vf > k.reverseEngageSpeed || !canReverse) vf -= k.brake * brake * dt * Mathf.Lerp(1f, hd.brakeDriftBrakeFactor, _brakeDrift);
                else if (vf > -vmaxReverse) vf = Mathf.Max(vf - k.reverseAccel * brake * dt, -vmaxReverse);
            }
            if (hb) vf -= hd.handbrakeDrag * dt;
            vf = Mathf.MoveTowards(vf, 0f, k.coastDrag * dt);
            if (vf > vmax) vf -= (off ? k.overSpeedDragOffroad : k.overSpeedDragRoad) * dt;
            else if (vf < -vmaxReverse) vf += (off ? k.overSpeedDragOffroad : k.overSpeedDragRoad) * dt;
            if (!canReverse && vf < 0f) vf = 0f;
        }

        float target = steerInput * p.steerMax / (1f + Mathf.Abs(vf) / p.steerFalloff);
        if (p.springSteer)
        {
            // Damped spring: a short lag and a small overshoot
            float w = 2f * Mathf.PI * p.steerSpringHz;
            _steerSpeed += (w * w * (target - _steer) - 2f * p.steerSpringDamping * w * _steerSpeed) * dt;
            _steerSpeed = Mathf.Clamp(_steerSpeed, -p.steerRate, p.steerRate);
            float steerLimit = p.steerMax * (1f + p.steerOvershootLimit);
            _steer = Mathf.Clamp(_steer + _steerSpeed * dt, -steerLimit, steerLimit);
        }
        else _steer += Mathf.Clamp(target - _steer, -p.steerRate * dt, p.steerRate * dt);

        _oilLeft = Mathf.Max(0f, _oilLeft - dt);
        float yaw = vf * Mathf.Tan(_steer + _pullSide * penalty * _crash.penaltyPullAngle) / k.wheelbase;
        float lim = p.gripMax / Mathf.Max(Mathf.Abs(vf), 1f);
        yaw = Mathf.Clamp(yaw, -lim, lim);
        if (_oilLeft > 0f) yaw *= k.oilSteerFactor;
        if (_airborne) yaw *= k.airSteerFactor;
        // The handbrake drift holds the nose at an angle to the travel; steering into it or against it shifts that angle
        if (hb) yaw += hd.handbrakeHold * (slip + _driftSide * hd.handbrakeAngle);
        else if (_brakeDrift > 0f) yaw += _brakeDrift * hd.brakeDriftHold * (slip + _driftSide * hd.brakeDriftAngle);
        float yawTotal = yaw + _spin;
        _yawRateNow = yawTotal;
        _heading += yawTotal * dt;
        _spin *= Mathf.Exp(-(_crashSpin ? _crash.crashSpinDecay : _recoverLeft > 0f ? Mathf.Max(k.spinDecay, hd.recoverSpinDecay) : k.spinDecay) * dt);
        if (Mathf.Abs(_spin) < 0.05f) _crashSpin = false;

        // Fast and turning: the truck's momentum is left behind as the nose swings round, so it slides sideways.
        // With the handbrake (and in the whip after it) the swing from spin counts too.
        float drift = Mathf.Clamp01((vf - p.driftMinSpeed) / Mathf.Max(0.01f, k.maxSpeed - p.driftMinSpeed));
        if (!_airborne)
        {
            if (hb) vl -= vf * yawTotal * dt * hd.handbrakeSlip;
            else if (_whipLeft > 0f) vl -= vf * yawTotal * dt * p.driftSlip;
            else if (_brakeDrift > 0f) vl -= vf * yawTotal * dt * Mathf.Lerp(p.driftSlip * drift, hd.handbrakeSlip, _brakeDrift);
            else vl -= vf * yaw * dt * p.driftSlip * drift;
        }

        // Only a road with a centre line holds the heading; the city does not
        if (_road.TryGetGuideHeading(Ground(_position), out float roadHeading))
            _heading = Mathf.Clamp(_heading, roadHeading - k.headingClamp, roadHeading + k.headingClamp);

        // The faster it goes the less the tyres bite, so a slide lasts longer at speed; the handbrake frees the rear
        if (!_airborne)
        {
            float gripRate = _oilLeft > 0f ? k.oilGrip : hb ? hd.handbrakeGrip : Mathf.Lerp(Mathf.Lerp(p.grip, p.driftGrip, drift), hd.brakeDriftGrip, _brakeDrift);
            // Brake and steering let go, or a drift just ended: the tyres bite and the slide bleeds into forward motion
            if (extras && !hb && _oilLeft <= 0f && _brakeDrift <= 0f && (_recoverLeft > 0f || Mathf.Abs(steerInput) < hd.straightSteer))
                gripRate = Mathf.Max(gripRate, hd.recoverGrip);
            vl *= Mathf.Exp(-gripRate * dt);
        }

        // Light air control: tilt the truck, levelling slowly; on the ground the tilt settles
        if (extras && _airborne)
        {
            float level = Mathf.Exp(-hd.airTiltLevelRate * dt);
            _airRoll = Mathf.Clamp((_airRoll - steerInput * hd.airTiltRate * dt) * level, -hd.airTiltMax, hd.airTiltMax);
            _airPitch = Mathf.Clamp((_airPitch + (brake - gas) * hd.airTiltRate * dt) * level, -hd.airTiltMax, hd.airTiltMax);
        }
        else
        {
            float settle = Mathf.Exp(-hd.airTiltSettleRate * dt);
            _airRoll *= settle;
            _airPitch *= settle;
        }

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
                Land();
            }
        }
        _bodySpeed += (-k.suspensionK * _body - k.suspensionC * _bodySpeed) * dt;
        _body = Mathf.Clamp(_body + _bodySpeed * dt, k.bodyMin, k.bodyMax);
    }

    // Story 009: a flat landing is clean, a landing far off flat (tilted or sliding) is a crash with the story-006 penalty.
    // A truck launched by a crash lands without a verdict.
    private void Land()
    {
        HandlingTuning hd = _handling;
        if (!hd.Extras) return;
        float slideDegrees = Mathf.Abs(SlipAngle) * Mathf.Rad2Deg * hd.landingSlipWeight;
        float off = Mathf.Max(Mathf.Abs(_airPitch), Mathf.Abs(_airRoll)) + slideDegrees;
        if (_rollRate != 0f) OnLanded?.Invoke(LandingKind.Neutral);
        else if (off <= hd.cleanLandingTilt) OnLanded?.Invoke(LandingKind.Clean);
        else if (off >= hd.badLandingTilt)
        {
            ApplyImpulse(new TruckHit
            {
                Spin = (_lateral < 0f ? -1f : 1f) * hd.badLandingSpin,
                IsCrash = true,
                Severity = Mathf.Lerp(hd.badLandingSeverityMin, 1f, Mathf.InverseLerp(hd.badLandingTilt, hd.badLandingTiltMax, off)),
                Point = _position,
            });
            OnLanded?.Invoke(LandingKind.Bad);
        }
        else OnLanded?.Invoke(LandingKind.Neutral);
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
        _crashSpin = false;
        _steerSpeed = 0f;
        _handbrakeOn = false;
        _brakeDrift = 0f;
        _recoverLeft = 0f;
        _whipLeft = 0f;
        _boosting = false;
        _airPitch = 0f;
        _airRoll = 0f;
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
