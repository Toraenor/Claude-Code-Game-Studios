using UnityEngine;

/// <summary>
/// A customer who waits on the sidewalk at one delivery stop. Implements story-012 (design/game-brief.md, MVP feature 4,
/// delivery step). <see cref="DeliveryRun"/> spawns a few from the Customer prefab, calls <see cref="Bind"/> once, then
/// <see cref="GoTo"/> for each order the customer stands for (they are reused, story 018), and <see cref="Serve"/> or
/// <see cref="GiveUp"/> when it is delivered or lost. The customer reads the run (<see cref="DeliveryRun.ZoneSlot"/>,
/// <see cref="DeliveryRun.WaitingForPizza"/>, <see cref="DeliveryRun.WrongPizza"/>, <see cref="DeliveryRun.TooFast"/>,
/// <see cref="DeliveryRun.WaitLeft"/>, <see cref="DeliveryRun.TimeLeft"/>, <see cref="DeliveryRun.State"/>) and never changes it.
/// It is not a crash solid (crashes use layout rectangles) and has no collider.
/// Animation is procedural: the named parts of the model (Head, Arm_L, Arm_R, Leg_L, Leg_R) are turned about their own joints
/// (each part's origin is its joint), no skeleton or clips. All values are in <see cref="CustomerTuning"/>.
/// <para>States: Hidden (free) -> Waiting (reactions below) -> Catching (box in flight) -> Celebrating -> Leaving -> Gone;
/// or Waiting -> Leaving when the customer gives up. When the shift ends meanwhile with a star, the customer keeps celebrating.</para>
/// <para>Reactions while Waiting, highest first: run lost (slump), truck in this zone too fast (step back, wave down), truck
/// in this zone with an empty rack or only other pizzas (shrug), own wait or the shift nearly over (hurry), truck near (wave), idle.</para>
/// </summary>
public class Customer : MonoBehaviour
{
    [SerializeField] private CustomerTuning _tuning;
    [Tooltip("The hand-off pizza box (Assets/Prefabs/HandoffBox.prefab).")]
    [SerializeField] private GameObject _boxPrefab;
    [Tooltip("One child per customer model (each holds a customer FBX with Head, Arm_L, Arm_R, Leg_L, Leg_R parts). The stop's seed picks one; the rest are hidden.")]
    [SerializeField] private GameObject[] _models;

    private enum State { Hidden, Waiting, Catching, Celebrating, Leaving, Gone }

    // Pose: angles in degrees. Arm pitch swings forward (negative) / back about the shoulder, roll raises the arm out to the side.
    private struct Pose
    {
        public float armLPitch, armLRoll, armRPitch, armRRoll, headYaw, headPitch, legL, legR, lean, lift, stepBack;

        public static Pose Lerp(Pose a, Pose b, float t) => new Pose
        {
            armLPitch = Mathf.Lerp(a.armLPitch, b.armLPitch, t), armLRoll = Mathf.Lerp(a.armLRoll, b.armLRoll, t),
            armRPitch = Mathf.Lerp(a.armRPitch, b.armRPitch, t), armRRoll = Mathf.Lerp(a.armRRoll, b.armRRoll, t),
            headYaw = Mathf.Lerp(a.headYaw, b.headYaw, t), headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t),
            legL = Mathf.Lerp(a.legL, b.legL, t), legR = Mathf.Lerp(a.legR, b.legR, t),
            lean = Mathf.Lerp(a.lean, b.lean, t), lift = Mathf.Lerp(a.lift, b.lift, t), stepBack = Mathf.Lerp(a.stepBack, b.stepBack, t),
        };
    }

    private class Part
    {
        public Transform transform;
        public Quaternion rest;   // rotation relative to the customer root at rest
        public float outward = 1f;   // +1 when the part is on the root's +x side, -1 on the other
    }

    private class Rig
    {
        public Part head, armL, armR, legL, legR;
    }

    private DeliveryRun _run;
    private CityBuilder _city;
    private Rig[] _rigs;   // one per model
    private int _index = -1;
    private int _slot = -1;
    private Vector2 _spot;
    private State _state = State.Hidden;
    private float _stateTime;
    private Pose _pose;
    private Rig _rig;
    private Vector3 _basePosition;
    private Quaternion _baseRotation;
    private Vector3 _forward;   // towards the street, on the ground
    private Transform _box;
    private Vector3 _boxStart;
    private float _boxTime;
    private bool _ready;
    private float _phase;

    /// <summary>True once <see cref="Bind"/> has set the customer up.</summary>
    public bool Ready => _ready;

    /// <summary>Which customer of the shift this is (0 = the first), or -1 before the first <see cref="GoTo"/>.</summary>
    public int Stop => _index;

    /// <summary>The waiting slot this customer stands for (0 = A), or -1 before the first <see cref="GoTo"/>.</summary>
    public int Slot => _slot;

    /// <summary>True while the customer is waiting for their pizza.</summary>
    public bool IsWaiting => _state == State.Waiting;

    /// <summary>True when the customer can be sent to a new stop: not waiting, cheering or walking off.</summary>
    public bool Free => _ready && (_state == State.Hidden || _state == State.Gone);

    /// <summary>Sets the customer up for a run, hidden. Called once by <see cref="DeliveryRun"/>, before <see cref="GoTo"/>.</summary>
    public void Bind(DeliveryRun run, CityBuilder city)
    {
        if (_tuning == null || _boxPrefab == null || _models == null || _models.Length == 0)
        {
            Debug.LogError("Customer: the tuning, the hand-off box prefab or the models are not assigned. Use the Customer prefab (Assets/Prefabs/Customer.prefab).", this);
            enabled = false;
            return;
        }
        _run = run;
        _city = city;
        // The rest pose is read here, once: later the parts are posed
        _rigs = new Rig[_models.Length];
        for (int i = 0; i < _models.Length; i++)
        {
            _rigs[i] = FindParts(_models[i].transform);
            if (_rigs[i] == null) { enabled = false; return; }
        }
        _ready = true;
        SetState(State.Hidden);
    }

    /// <summary>
    /// Sends the customer to a stop as the shift's customer number <paramref name="index"/>, standing for waiting slot
    /// <paramref name="slot"/>: picks the model, stands it on the sidewalk beside the stop facing the street, and shows it waiting.
    /// </summary>
    public void GoTo(int index, Vector2 spot, int slot)
    {
        if (!_ready) return;
        if (_box != null) Destroy(_box.gameObject);
        _box = null;
        _index = index;
        _slot = slot;
        _spot = spot;
        _phase = index * 1.7f;   // so the customers do not move in step

        // Model by seed: a start from the seed, then one step per stop, so a run looks the same every time
        int start = new RouteRandom(_run.Tuning.seed + 7919).Index(_models.Length);
        int model = (start + index) % _models.Length;
        for (int i = 0; i < _models.Length; i++) _models[i].SetActive(i == model);
        _rig = _rigs[model];

        Place(_city);
        _pose = new Pose();
        SetState(State.Waiting);
        ApplyPose(_pose);
    }

    /// <summary>The pizza was handed over: the box flies to the customer, who cheers and walks off.</summary>
    public void Serve()
    {
        if (_state == State.Waiting) SetState(State.Catching);
    }

    /// <summary>The customer waited too long: they turn and walk off without a pizza.</summary>
    public void GiveUp()
    {
        if (_state == State.Waiting) SetState(State.Leaving);
    }

    // Finds the named parts and records their rest turns (relative to this root) and sides; null when one is missing
    private Rig FindParts(Transform model)
    {
        Part Find(string partName)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == partName)
                    return new Part
                    {
                        transform = t,
                        rest = Quaternion.Inverse(transform.rotation) * t.rotation,
                        outward = transform.InverseTransformPoint(t.position).x >= 0f ? 1f : -1f,
                    };
            return null;
        }
        Rig rig = new Rig { head = Find("Head"), armL = Find("Arm_L"), armR = Find("Arm_R"), legL = Find("Leg_L"), legR = Find("Leg_R") };
        if (rig.head == null || rig.armL == null || rig.armR == null || rig.legL == null || rig.legR == null)
        {
            Debug.LogError("Customer: model '" + model.name + "' lacks one of the parts Head, Arm_L, Arm_R, Leg_L, Leg_R.", this);
            return null;
        }
        return rig;
    }

    // Stands on the sidewalk beside the stop, perpendicular to its street, facing it. The side comes from the seed; the side that
    // faces the district's outer wall (no sidewalk there) is skipped.
    private void Place(CityBuilder city)
    {
        CityTuning c = city.CityTuning;
        CityLayout layout = city.Layout;
        int ix = Mathf.Clamp(Mathf.RoundToInt((_spot.x - c.streetWidth / 2f) / c.Pitch), 0, c.blocksX);
        int iz = Mathf.Clamp(Mathf.RoundToInt((_spot.y - c.streetWidth / 2f) / c.Pitch), 0, c.blocksZ);
        bool streetAlongZ = Mathf.Abs(_spot.x - layout.StreetCenter(ix)) <= Mathf.Abs(_spot.y - layout.StreetCenter(iz));
        Vector2 across = streetAlongZ ? Vector2.right : Vector2.up;
        float side = new RouteRandom(_run.Tuning.seed + 104729 + _index).Next() < 0.5f ? -1f : 1f;
        float distance = c.streetWidth / 2f + _tuning.curbClearance;
        Vector2 point = _spot + across * side * distance;
        if (point.x < _tuning.edgeMargin || point.y < _tuning.edgeMargin || point.x > c.SizeX - _tuning.edgeMargin || point.y > c.SizeZ - _tuning.edgeMargin)
        {
            side = -side;
            point = _spot + across * side * distance;
        }
        _forward = new Vector3(-across.x * side, 0f, -across.y * side);
        _basePosition = new Vector3(point.x, layout.HeightAt(point), point.y);
        _baseRotation = Quaternion.LookRotation(_forward, Vector3.up);
        transform.SetPositionAndRotation(_basePosition, _baseRotation);
    }

    private void SetState(State next)
    {
        _state = next;
        _stateTime = 0f;
        switch (next)
        {
            case State.Hidden:
            case State.Gone:
                gameObject.SetActive(false);
                break;
            case State.Waiting:
                gameObject.SetActive(true);
                break;
            case State.Catching:
                _boxStart = _run.Truck.Position + Vector3.up * _tuning.boxStartHeight;
                _box = Instantiate(_boxPrefab, _boxStart, Quaternion.identity).transform;
                _boxTime = 0f;
                break;
        }
    }

    private void Update()
    {
        if (!_ready) return;
        float dt = Time.deltaTime;
        _stateTime += dt;
        Pose target = TargetPose();
        _pose = Pose.Lerp(_pose, target, 1f - Mathf.Exp(-_tuning.poseSharpness * dt));
        UpdateState(dt);
        if (_state != State.Gone && _state != State.Hidden) ApplyPose(_pose);
    }

    // Moves the state on (the box in flight, the cheer's end, the walk off)
    private void UpdateState(float dt)
    {
        switch (_state)
        {
            case State.Catching:
                _boxTime += dt;
                float t = Mathf.Clamp01(_boxTime / _tuning.boxFlightSeconds);
                Vector3 hands = _basePosition + _forward * _tuning.catchReach + Vector3.up * _tuning.catchHeight;
                if (_box != null)
                {
                    _box.position = Vector3.Lerp(_boxStart, hands, t) + Vector3.up * (_tuning.boxArcHeight * 4f * t * (1f - t));
                    _box.rotation = Quaternion.Euler(0f, _boxTime * _tuning.boxSpin, 0f) * _baseRotation;
                }
                if (t >= 1f)
                {
                    if (_box != null) Destroy(_box.gameObject);   // vanishes into the customer
                    _box = null;
                    SetState(State.Celebrating);
                }
                break;
            case State.Celebrating:
                // When the shift ended with a star the customer keeps cheering; otherwise they walk off
                if (_stateTime >= _tuning.cheerSeconds && _run.State != RunState.Finished) SetState(State.Leaving);
                break;
            case State.Leaving:
                if (_stateTime >= _tuning.leaveSeconds) SetState(State.Gone);
                break;
        }
    }

    private float Wave(float speed) => Mathf.Sin((Time.time * speed + _phase) * Mathf.PI * 2f);

    // The pose the current state and the run ask for
    private Pose TargetPose()
    {
        Pose p = new Pose();
        float idle = Wave(_tuning.idleSpeed);
        p.lift = _tuning.idleBobHeight * (0.5f + 0.5f * idle);
        p.armLRoll = p.armRRoll = _tuning.restArmOut + _tuning.idleArmSway * idle * 0.5f + _tuning.idleArmSway * 0.5f;
        p.headYaw = 8f * Wave(_tuning.idleSpeed * 0.37f);

        switch (_state)
        {
            case State.Waiting:
                WaitingPose(ref p);
                break;
            case State.Catching:
                p.armLPitch = p.armRPitch = -_tuning.catchArmAngle;
                p.armLRoll = p.armRRoll = 12f;
                LookAtTruck(ref p);
                break;
            case State.Celebrating:
                p.armLRoll = p.armRRoll = _tuning.cheerArmAngle + 8f * Wave(6f);
                p.lift = _tuning.jumpHeight * Mathf.Abs(Wave(_tuning.jumpSpeed / 2f));
                p.headPitch = -10f;
                break;
            case State.Leaving:
                float step = Wave(_tuning.walkStepSpeed);
                p.legL = _tuning.walkLegSwing * step;
                p.legR = -_tuning.walkLegSwing * step;
                p.armLPitch = -_tuning.walkLegSwing * step;
                p.armRPitch = _tuning.walkLegSwing * step;
                p.lift = 0.03f * Mathf.Abs(step);
                break;
        }
        return p;
    }

    private void WaitingPose(ref Pose p)
    {
        if (_run.State == RunState.TimedOut)
        {
            // Slumped: head and body hang forward, arms behind
            p.headPitch = _tuning.slumpHead;
            p.lean = _tuning.slumpLean;
            p.armLPitch = p.armRPitch = 10f;
            p.armLRoll = p.armRRoll = 4f;
            p.lift = 0f;
            return;
        }
        bool running = _run.State == RunState.Running;
        bool here = running && _run.ZoneSlot == _slot;
        bool near = _run.DistanceTo(_spot) <= _tuning.waveDistance;
        if (near) LookAtTruck(ref p);

        if (here && _run.TooFast)
        {
            // Steps back and waves both arms down at the truck
            p.stepBack = _tuning.stepBackDistance;
            p.armLPitch = p.armRPitch = -(_tuning.slowDownArmAngle + _tuning.slowDownSwing * Wave(_tuning.slowDownSpeed));
            p.armLRoll = p.armRRoll = 10f;
        }
        else if (here && (_run.WaitingForPizza || _run.WrongPizza))
        {
            // Shrug and shake the head
            p.armLPitch = p.armRPitch = -_tuning.shrugArmForward;
            p.armLRoll = p.armRRoll = _tuning.shrugArmOut;
            p.headYaw = _tuning.shakeAngle * Wave(_tuning.shakeSpeed);
            p.lift = 0.04f;
        }
        else if (running && (_run.WaitLeft(_slot) <= _tuning.hurrySeconds || _run.TimeLeft <= _tuning.hurrySeconds))
        {
            // Impatient: both arms up and shaking, a foot tapping
            float shake = _tuning.hurrySwing * Wave(_tuning.hurrySpeed);
            p.armLRoll = _tuning.hurryArmAngle + shake;
            p.armRRoll = _tuning.hurryArmAngle - shake;
            p.legL = _tuning.hurryTap * Mathf.Max(0f, Wave(_tuning.hurrySpeed));
        }
        else if (near)
        {
            // Waves the right arm to flag the driver down
            p.armRRoll = _tuning.waveArmAngle + _tuning.waveSwing * Wave(_tuning.waveSpeed);
        }
    }

    // The head follows the truck, clamped
    private void LookAtTruck(ref Pose p)
    {
        Vector3 local = Quaternion.Inverse(_baseRotation) * (_run.Truck.Position - _basePosition);
        float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        p.headYaw = Mathf.Clamp(yaw, -_tuning.lookLimit, _tuning.lookLimit);
    }

    // Puts the root and the parts in the pose. Rotations are composed in the root's space on top of each part's rest turn,
    // so they do not depend on how the importer oriented the parts.
    private void ApplyPose(Pose p)
    {
        Vector3 position = _basePosition - _forward * p.stepBack + Vector3.up * p.lift;
        float turn = 0f;
        float scale = 1f;
        if (_state == State.Leaving)
        {
            float u = Mathf.Clamp01(_stateTime / _tuning.turnSeconds);
            turn = 180f * u;
            // walks away from the street (the way the customer faced, reversed)
            float walked = Mathf.Max(0f, _stateTime) * _tuning.walkSpeed;
            position -= _forward * walked;
            scale = Mathf.Clamp01((_tuning.leaveSeconds - _stateTime) / Mathf.Max(0.01f, _tuning.shrinkSeconds));
        }
        Quaternion rotation = Quaternion.AngleAxis(turn, Vector3.up) * _baseRotation * Quaternion.Euler(p.lean, 0f, 0f);
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = Vector3.one * scale;

        Swing(_rig.armL, p.armLPitch, p.armLRoll);
        Swing(_rig.armR, p.armRPitch, p.armRRoll);
        Swing(_rig.legL, p.legL, 0f);
        Swing(_rig.legR, p.legR, 0f);
        _rig.head.transform.rotation = transform.rotation * Quaternion.AngleAxis(p.headYaw, Vector3.up) * Quaternion.AngleAxis(p.headPitch, Vector3.right) * _rig.head.rest;
    }

    // Pitch swings the part forward (negative) or back about its joint; roll raises it out to the side of the body
    private void Swing(Part part, float pitch, float roll)
    {
        Quaternion delta = Quaternion.AngleAxis(roll * part.outward, Vector3.forward) * Quaternion.AngleAxis(pitch, Vector3.right);
        part.transform.rotation = transform.rotation * delta * part.rest;
    }
}
