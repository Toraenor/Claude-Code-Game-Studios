using UnityEngine;

/// <summary>
/// The cook's character: a low-poly monkey animated procedurally, no skeleton or clips. Implements story-013
/// (design/game-brief.md, MVP features 2 and 3, and the Look). It sits on the Cook prefab next to <see cref="CookController"/>,
/// READS the controller and the kitchen (<see cref="CookController.Velocity"/>, <see cref="CookController.Height"/>,
/// <see cref="CookController.InControl"/>, <see cref="CookController.Current"/>, <see cref="Kitchen.Held"/>,
/// <see cref="Kitchen.HeldDropped"/>) and never changes them. Collision, physics and the controller's turning of the Model are untouched.
/// <para>The model (Assets/Models/cook_monkey.fbx, wrapped in the CookMonkey prefab) has single-mesh parts that are direct children
/// of the FBX root, each with its origin on its joint: Body, Head, Hat, Ear_L, Ear_R, Arm_L, Arm_R, Leg_L, Leg_R, Tail_1..3, and an
/// empty HandAnchor_R at the right hand. Like <see cref="Customer"/>, the parts are found by name and posed on top of their rest
/// rotations, composed in the character frame (the CookMonkey root), so the importer's orientation does not matter. Because the
/// parts are not parented to each other, the script moves the joints itself (hat and ears follow the head, the hand anchor the right
/// arm, each tail segment the one before it).</para>
/// <para>Poses, highest priority first: oops (dropped what was held), airborne, stumble, then reach (the act button has something to do),
/// carry, waddle walk and idle. The jolt lean, the flail and the springs on top of them (hat, ears, tail chain, fed by the truck's
/// acceleration) always run. All values are in <see cref="CookCharacterTuning"/>.</para>
/// </summary>
[DefaultExecutionOrder(-50)]
public class CookCharacter : MonoBehaviour
{
    [SerializeField] private CookCharacterTuning _tuning;
    [Tooltip("The cook this character moves with (on the same object).")]
    [SerializeField] private CookController _controller;
    [Tooltip("Root of the CookMonkey model (a child of the cook's Model). Parts are searched below it.")]
    [SerializeField] private Transform _frame;

    private const float AirborneHeight = 0.001f;
    private const float MinStep = 1f / 240f;
    private const float MaxStep = 0.05f;
    private const float MaxAccel = 80f;

    private static readonly string[] PartNames =
    {
        "Body", "Head", "Hat", "Ear_L", "Ear_R", "Arm_L", "Arm_R", "Leg_L", "Leg_R", "Tail_1", "Tail_2", "Tail_3", "HandAnchor_R",
    };

    private class Part
    {
        public Transform t;
        public Quaternion rest;           // rotation relative to the frame at rest
        public Vector3 restPos;           // joint position in the frame at rest
        public Vector3 restScale;
        public float outward = 1f;        // +1 on the frame's +x side, -1 on the other
        public Part parent;               // the part whose joint this one rides on
        public bool onBody;               // joint sits on the body: follows its squash
        public Vector3 stretchAxisFrame;  // limb direction in the frame (zero when it cannot stretch)
        public Vector3 stretchAbs;        // |limb direction| in the part's own axes
        public float stretch;
        public Quaternion cum = Quaternion.identity;   // turn of this joint and the ones above it, in the frame
        public Vector3 worldPos;
    }

    private struct Spring
    {
        public Vector3 pos, vel;

        public void Step(Vector3 target, float stiffness, float damping, float dt, float maxStep)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / Mathf.Max(0.0005f, maxStep)), 1, 24);
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                vel += ((target - pos) * stiffness - vel * damping) * h;
                pos += vel * h;
            }
        }
    }

    // Limb pose in degrees (pitch forward negative, roll raises out to the side) plus body values
    private struct Pose
    {
        public float armLPitch, armLRoll, armRPitch, armRRoll, legL, legR, headYaw, headPitch, squash, lift, reach;

        public static Pose Lerp(Pose a, Pose b, float t) => new Pose
        {
            armLPitch = Mathf.Lerp(a.armLPitch, b.armLPitch, t), armLRoll = Mathf.Lerp(a.armLRoll, b.armLRoll, t),
            armRPitch = Mathf.Lerp(a.armRPitch, b.armRPitch, t), armRRoll = Mathf.Lerp(a.armRRoll, b.armRRoll, t),
            legL = Mathf.Lerp(a.legL, b.legL, t), legR = Mathf.Lerp(a.legR, b.legR, t),
            headYaw = Mathf.Lerp(a.headYaw, b.headYaw, t), headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t),
            squash = Mathf.Lerp(a.squash, b.squash, t), lift = Mathf.Lerp(a.lift, b.lift, t), reach = Mathf.Lerp(a.reach, b.reach, t),
        };
    }

    private Kitchen _kitchen;
    private bool _ready;
    private Part _body, _head, _hat, _earL, _earR, _armL, _armR, _legL, _legR, _tail1, _tail2, _tail3, _hand;
    private Part[] _inOrder;
    private Vector3 _frameRestPos;
    private Quaternion _frameRestRot;

    private Pose _pose;
    private Spring _lean, _hatSpring, _earSpring;
    private readonly Spring[] _tailSprings = new Spring[3];

    // Sensing
    private bool _hasPrev;
    private Vector3 _prevKitchenPos, _kitchenVel, _prevKitchenVel, _truckAccel;
    private Vector2 _prevCookVelocity;
    private Vector3 _cookAccelWorld;
    private float _prevHeight, _heightVel, _vertAccel;
    private float _phase;       // walk cycles
    private float _flail;
    private bool _wasAirborne, _wasStumbling;
    private float _stumbleTime;
    private Vector2 _fallDir = Vector2.down;   // the way the body falls, in the frame (x, z)
    private float _landKick;
    private float _oopsTime = float.MaxValue;
    private float _offset;      // desynchronises idle motions between cooks

    /// <summary>The right-hand anchor held items are attached to, or null before the character is set up.</summary>
    public Transform HandAnchor => _hand != null ? _hand.t : null;

    /// <summary>
    /// Where a held item goes: the right hand (<c>HandAnchor_R</c>) plus the tuning's offset, in world space.
    /// False until the character has found its parts; <see cref="Kitchen"/> then keeps its own carry position.
    /// </summary>
    public bool TryGetHeldPosition(out Vector3 world)
    {
        if (!_ready || _hand == null)
        {
            world = default;
            return false;
        }
        world = _hand.t.position + _frame.TransformVector(_tuning.heldOffset);
        return true;
    }

    private void Awake()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        if (_tuning == null || _controller == null || _frame == null || _kitchen == null)
        {
            Debug.LogError("CookCharacter: the tuning, the cook controller, the model frame or the kitchen is missing. Use the Cook prefab (Assets/Prefabs/Cook.prefab) inside the Kitchen prefab; run PizzaRush/Set Up Cook Character.", this);
            enabled = false;
            return;
        }
        if (!FindParts()) { enabled = false; return; }
        _offset = Mathf.Abs((gameObject.name.GetHashCode() & 0x7fffffff) % 97) * 0.173f;
        _ready = true;
    }

    private void OnEnable()
    {
        if (_kitchen != null) _kitchen.HeldDropped += OnHeldDropped;
    }

    private void OnDisable()
    {
        if (_kitchen != null) _kitchen.HeldDropped -= OnHeldDropped;
    }

    private void OnHeldDropped() => _oopsTime = 0f;

    // ---- Setup ----

    private bool FindParts()
    {
        _frameRestPos = _frame.localPosition;
        _frameRestRot = _frame.localRotation;
        Transform[] all = _frame.GetComponentsInChildren<Transform>(true);
        Part Find(string partName)
        {
            foreach (Transform t in all)
                if (t.name == partName)
                {
                    Part p = new Part
                    {
                        t = t,
                        rest = Quaternion.Inverse(_frame.rotation) * t.rotation,
                        restPos = _frame.InverseTransformPoint(t.position),
                        restScale = t.localScale,
                    };
                    p.outward = p.restPos.x >= 0f ? 1f : -1f;
                    return p;
                }
            return null;
        }

        System.Collections.Generic.List<string> missing = new System.Collections.Generic.List<string>();
        Part Need(string partName)
        {
            Part p = Find(partName);
            if (p == null) missing.Add(partName);
            return p;
        }
        _body = Need("Body"); _head = Need("Head"); _hat = Need("Hat"); _earL = Need("Ear_L"); _earR = Need("Ear_R");
        _armL = Need("Arm_L"); _armR = Need("Arm_R"); _legL = Need("Leg_L"); _legR = Need("Leg_R");
        _tail1 = Need("Tail_1"); _tail2 = Need("Tail_2"); _tail3 = Need("Tail_3"); _hand = Need("HandAnchor_R");
        if (missing.Count > 0)
        {
            Debug.LogError("CookCharacter: the model lacks the parts " + string.Join(", ", missing) + " (expected " + string.Join(", ", PartNames) + ").", this);
            return false;
        }

        _hat.parent = _head; _earL.parent = _head; _earR.parent = _head;
        _hand.parent = _armR;
        _tail2.parent = _tail1; _tail3.parent = _tail2;
        _head.onBody = _armL.onBody = _armR.onBody = _tail1.onBody = true;
        MakeStretchable(_armL);
        MakeStretchable(_armR);
        // Parents before children
        _inOrder = new[] { _body, _head, _hat, _earL, _earR, _armL, _armR, _hand, _legL, _legR, _tail1, _tail2, _tail3 };
        return true;
    }

    // A limb stretches along the part's own axis that points from its joint to the middle of its mesh
    private static void MakeStretchable(Part p)
    {
        MeshFilter filter = p.t.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        Vector3 c = filter.sharedMesh.bounds.center;
        if (c.sqrMagnitude < 1e-8f) return;
        Vector3 a = Mathf.Abs(c.x) >= Mathf.Abs(c.y) && Mathf.Abs(c.x) >= Mathf.Abs(c.z) ? new Vector3(Mathf.Sign(c.x), 0f, 0f)
            : Mathf.Abs(c.y) >= Mathf.Abs(c.z) ? new Vector3(0f, Mathf.Sign(c.y), 0f) : new Vector3(0f, 0f, Mathf.Sign(c.z));
        p.stretchAbs = new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));
        p.stretchAxisFrame = p.rest * a;
    }

    // ---- Per frame ----

    private void LateUpdate()
    {
        if (!_ready || !_kitchen.enabled) return;
        float dt = Mathf.Clamp(Time.deltaTime, MinStep, MaxStep);
        CookCharacterTuning tn = _tuning;

        Sense(dt, out Vector3 drive, out Vector3 joltPush);
        bool control = _controller.InControl;
        bool airborne = _controller.Height > AirborneHeight;
        bool stumbling = !control && !airborne;
        float speed = control ? _controller.Velocity.magnitude : 0f;
        float full = tn.fullSpeed > 0f ? tn.fullSpeed : Mathf.Max(0.1f, _kitchen.Tuning.walkSpeed);
        float walk = speed > tn.standSpeed ? Mathf.Clamp01(speed / full) : 0f;
        // Cycle rate follows the cook's own speed (kitchen-local, so the truck's motion never drives the legs), clamped to a sane maximum
        float cycleRate = Mathf.Min(speed * tn.stepsPerMetre, tn.maxCyclesPerSecond);
        _phase += cycleRate * dt;
        if (_phase > 1000f) _phase -= 1000f;

        UpdateStumble(stumbling, dt);
        if (_wasAirborne && !airborne) _landKick = tn.landSquash;
        _wasAirborne = airborne;
        _landKick = Mathf.Max(0f, _landKick - _landKick * tn.landSquashDecay * dt - 0.0005f);
        if (_oopsTime < float.MaxValue) _oopsTime += dt;
        float oops = _oopsTime < tn.oopsSeconds ? 1f - _oopsTime / Mathf.Max(0.01f, tn.oopsSeconds) : 0f;

        // Flail: a push well above ordinary walking acceleration
        float excess = joltPush.magnitude;
        float level = Mathf.Clamp01((excess - tn.flailThreshold) / Mathf.Max(0.01f, tn.flailFull - tn.flailThreshold));
        _flail = Mathf.Max(Mathf.Max(0f, _flail - dt / Mathf.Max(0.01f, tn.flailDecaySeconds)), level);

        Pose target = TargetPose(tn, walk, speed, airborne, stumbling, oops);
        _pose = Pose.Lerp(_pose, target, 1f - Mathf.Exp(-tn.poseSharpness * dt));

        // Lean of the whole body (spring: it wobbles back after a shove)
        Vector3 leanTarget = LeanTarget(tn, joltPush, airborne, stumbling, oops);
        _lean.Step(leanTarget, tn.leanStiffness, tn.leanDamping, dt, tn.springStep);

        // Secondary motion springs: hat, ears, tail chain, driven by the world acceleration in the character's axes
        Vector3 a = _frame.InverseTransformDirection(drive);
        a.y = _vertAccel;
        Vector3 hatTarget = ClampXZ(new Vector3(-a.x, -a.y, -a.z) * tn.hatTiltPerAccel, tn.hatTiltMax);
        _hatSpring.Step(hatTarget, tn.hatStiffness, tn.hatDamping, dt, tn.springStep);
        Vector3 earTarget = ClampXZ(new Vector3(-a.x * tn.earTiltPerAccel, -a.y * tn.earFlapPerAccel, -a.z * tn.earTiltPerAccel), tn.earTiltMax);
        earTarget.y = Mathf.Clamp(earTarget.y, -tn.earTiltMax, tn.earTiltMax);
        _earSpring.Step(earTarget, tn.earStiffness, tn.earDamping, dt, tn.springStep);
        Vector3 tailDrive = ClampXZ(new Vector3(-a.x, 0f, -a.z) * tn.tailSwingPerAccel, tn.tailSwingMax);
        for (int i = 0; i < _tailSprings.Length; i++)
            _tailSprings[i].Step(i == 0 ? tailDrive : _tailSprings[i - 1].pos, tn.tailStiffness, tn.tailDamping, dt, tn.springStep);

        Apply(tn, walk);
    }

    // Reads the truck's and the cook's motion. drive = world acceleration of the cook's head (truck + cook); joltPush = the part of
    // the cook's own acceleration above ordinary walking, in the character's axes (x, y unused, z).
    private void Sense(float dt, out Vector3 drive, out Vector3 joltPush)
    {
        CookCharacterTuning tn = _tuning;
        float smooth = 1f - Mathf.Exp(-tn.accelSmoothing * dt);
        Vector3 kitchenPos = _kitchen.transform.position;
        Vector2 cookVelocity = _controller.Velocity;
        float height = _controller.Height;
        if (!_hasPrev)
        {
            _prevKitchenPos = kitchenPos;
            _prevCookVelocity = cookVelocity;
            _prevHeight = height;
            _hasPrev = true;
        }

        Vector3 rawVelocity = (kitchenPos - _prevKitchenPos) / dt;
        _prevKitchenPos = kitchenPos;
        _prevKitchenVel = _kitchenVel;
        _kitchenVel = Vector3.Lerp(_kitchenVel, rawVelocity, smooth);
        Vector3 rawTruckAccel = Vector3.ClampMagnitude((_kitchenVel - _prevKitchenVel) / dt, MaxAccel);
        _truckAccel = Vector3.Lerp(_truckAccel, rawTruckAccel, smooth);

        Vector2 cookAccel2 = (cookVelocity - _prevCookVelocity) / dt;
        _prevCookVelocity = cookVelocity;
        Vector3 cookRaw = _kitchen.transform.TransformDirection(new Vector3(cookAccel2.x, 0f, cookAccel2.y));
        cookRaw = Vector3.ClampMagnitude(cookRaw, MaxAccel);
        _cookAccelWorld = Vector3.Lerp(_cookAccelWorld, cookRaw, smooth);

        float hv = (height - _prevHeight) / dt;
        _prevHeight = height;
        float rawVert = Mathf.Clamp((hv - _heightVel) / dt, -MaxAccel, MaxAccel);
        _heightVel = hv;
        _vertAccel = Mathf.Lerp(_vertAccel, (_truckAccel.y + rawVert) * tn.verticalShare, smooth);

        drive = _truckAccel + _cookAccelWorld;

        // What the cook's feet are shoved by, beyond what walking itself does
        float walking = _controller.InControl ? _kitchen.Tuning.walkAccel : 0f;
        Vector3 local = _frame.InverseTransformDirection(cookRaw);
        local.y = 0f;
        float mag = local.magnitude;
        joltPush = mag > walking ? local / mag * (mag - walking) : Vector3.zero;
    }

    private void UpdateStumble(bool stumbling, float dt)
    {
        if (stumbling && !_wasStumbling)
        {
            _stumbleTime = 0f;
            // Falls back against the way the cook is sliding (in the character's axes)
            Vector3 v = _frame.InverseTransformDirection(_kitchen.transform.TransformDirection(new Vector3(_controller.Velocity.x, 0f, _controller.Velocity.y)));
            Vector2 slide = new Vector2(v.x, v.z);
            _fallDir = slide.sqrMagnitude > 0.04f ? -slide.normalized : Vector2.down;
        }
        if (stumbling) _stumbleTime += dt;
        _wasStumbling = stumbling;
    }

    private bool StumbleActive(bool stumbling)
    {
        float total = _kitchen.Physics != null ? _kitchen.Physics.Tuning.stumbleSeconds : 0.6f;
        return stumbling && total - _stumbleTime > _tuning.stumbleRecoverLead;
    }

    private float Wave(float hz, float shift = 0f) => Mathf.Sin((Time.time * hz + _offset + shift) * Mathf.PI * 2f);

    private Pose TargetPose(CookCharacterTuning tn, float walk, float speed, bool airborne, bool stumbling, float oops)
    {
        Pose p = new Pose();
        float idle = 1f - walk;

        // Idle: breathing, looking around, arms hanging a little out
        p.squash = tn.breathSquash * Wave(tn.breathSpeed) * idle;
        p.armLRoll = p.armRRoll = tn.restArmOut + tn.idleArmSway * Wave(tn.breathSpeed * 1.7f) * idle;
        p.headYaw = tn.lookAroundYaw * (Wave(tn.lookAroundSpeed) + 0.5f * Wave(tn.lookAroundSpeed * 2.3f, 0.31f)) / 1.5f * idle;

        // Waddle walk
        float s = Mathf.Sin(_phase * Mathf.PI * 2f);
        p.legL = tn.legSwing * s * walk;
        p.legR = -tn.legSwing * s * walk;
        p.armLPitch = -tn.armSwing * s * walk;
        p.armRPitch = tn.armSwing * s * walk;
        p.lift = tn.waddleBob * Mathf.Abs(s) * walk;
        p.squash += tn.stepSquash * walk * Mathf.Max(0f, Mathf.Cos(_phase * Mathf.PI * 4f));

        // Carry and reach on the right arm
        if (_kitchen.Held != null)
        {
            p.armRPitch = -tn.carryArmRight;
            p.armRRoll = 4f;
            p.armLPitch = -tn.carryArmLeft;
            p.armLRoll = 14f;
        }
        bool reaching = !airborne && !stumbling && _controller.InControl && !_controller.ControlLocked
            && _controller.Current.HasValue && _controller.Current.Value.Run != null && speed <= tn.reachMaxSpeed;
        if (reaching)
        {
            p.armRPitch = -tn.reachArm;
            p.armRRoll = 0f;
            p.reach = tn.reachStretch * (1f + tn.reachPulse * Wave(tn.reachPulseSpeed));
        }

        // The truck shoves the cook: the arms flail
        if (_flail > 0.001f)
        {
            float f = _flail;
            float w = Wave(tn.flailSpeed);
            float w2 = Wave(tn.flailSpeed * 1.3f, 0.5f);
            p.armLRoll += f * (tn.flailArm * 0.55f + tn.flailArm * 0.45f * w);
            p.armRRoll += f * (tn.flailArm * 0.55f - tn.flailArm * 0.45f * w);
            p.armLPitch += f * tn.flailArm * 0.4f * w2;
            p.armRPitch -= f * tn.flailArm * 0.4f * w2;
        }

        if (stumbling && StumbleActive(true))
        {
            p.armLRoll = p.armRRoll = tn.stumbleArms + 12f * Wave(tn.flailSpeed);
            p.armLPitch = p.armRPitch = -20f;
            p.legL = tn.stumbleKick * Wave(tn.stumbleKickSpeed);
            p.legR = -p.legL;
            p.squash = tn.stumbleSquash;
            p.lift = -tn.stumbleDrop;
            p.headYaw = 15f * Wave(7f);
            p.headPitch = tn.airHeadPitch * 0.5f;
            p.reach = 0f;
        }
        if (airborne)
        {
            p.armLRoll = p.armRRoll = tn.airArms + tn.airFlutter * Wave(tn.airFlutterSpeed);
            p.armLPitch = p.armRPitch = 0f;
            p.legL = tn.airLegs * Wave(tn.airLegSpeed);
            p.legR = -p.legL;
            p.squash = -tn.airStretch;
            p.headPitch = tn.airHeadPitch;
            p.headYaw = 0f;
            p.lift = 0f;
            p.reach = 0f;
        }
        if (oops > 0f)
        {
            float k = oops;
            p.armLRoll = Mathf.Lerp(p.armLRoll, tn.oopsArms + 10f * Wave(tn.oopsShakeSpeed * 2f), k);
            p.armRRoll = Mathf.Lerp(p.armRRoll, tn.oopsArms + 10f * Wave(tn.oopsShakeSpeed * 2f, 0.5f), k);
            p.armLPitch = Mathf.Lerp(p.armLPitch, 0f, k);
            p.armRPitch = Mathf.Lerp(p.armRPitch, 0f, k);
            p.headYaw = Mathf.Lerp(p.headYaw, tn.oopsHeadShake * Wave(tn.oopsShakeSpeed), k);
            p.squash += tn.oopsSquash * k;
            p.reach = 0f;
        }
        p.squash += _landKick;
        return p;
    }

    // Target of the body's lean spring: x = pitch (forward positive), y unused, z = roll (degrees)
    private Vector3 LeanTarget(CookCharacterTuning tn, Vector3 joltPush, bool airborne, bool stumbling, float oops)
    {
        // Leans the way the shove goes, and the way braking throws the contents (against the truck's acceleration)
        Vector3 truck = _frame.InverseTransformDirection(-_truckAccel);
        Vector2 push = new Vector2(joltPush.x + truck.x, joltPush.z + truck.z) * tn.joltLeanPerAccel;
        push = Vector2.ClampMagnitude(push, tn.joltLeanMax);
        float pitch = push.y;
        float roll = -push.x;

        if (_kitchen.Held != null) pitch += tn.carryLean;
        if (!airborne && !stumbling && _controller.InControl && _controller.Current.HasValue && _controller.Current.Value.Run != null
            && _controller.Velocity.magnitude <= tn.reachMaxSpeed)
            pitch += tn.reachLean;
        if (stumbling && StumbleActive(true))
        {
            pitch += _fallDir.y * tn.stumbleTilt;
            roll += -_fallDir.x * tn.stumbleTilt;
        }
        pitch += tn.oopsLean * oops;
        return new Vector3(pitch, 0f, roll);
    }

    private static Vector3 ClampXZ(Vector3 v, float max)
    {
        Vector2 h = Vector2.ClampMagnitude(new Vector2(v.x, v.z), max);
        return new Vector3(h.x, Mathf.Clamp(v.y, -max, max), h.y);
    }

    // ---- Posing ----

    private void Apply(CookCharacterTuning tn, float walk)
    {
        float roll = _lean.pos.z + tn.waddleRoll * walk * Mathf.Sin(_phase * Mathf.PI * 2f);
        _frame.localPosition = _frameRestPos + Vector3.up * _pose.lift;
        _frame.localRotation = _frameRestRot * Quaternion.AngleAxis(roll, Vector3.forward) * Quaternion.AngleAxis(_lean.pos.x, Vector3.right);

        float sq = _pose.squash;
        Vector3 squash = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);

        _armR.stretch = _pose.reach;
        _armL.stretch = 0f;
        float tailWag = tn.tailWagWalk * walk * Mathf.Sin(_phase * Mathf.PI * 2f);
        float tailSway = tn.tailIdleSway * Wave(0.6f);

        Place(_body, Quaternion.identity, squash);
        Place(_head, Quaternion.AngleAxis(_pose.headYaw, Vector3.up) * Quaternion.AngleAxis(_pose.headPitch, Vector3.right), squash);
        Place(_hat, Tilt(_hatSpring.pos), squash);
        Place(_earL, EarTurn(_earL, _earSpring.pos), squash);
        Place(_earR, EarTurn(_earR, _earSpring.pos), squash);
        Place(_armL, Swing(_armL, _pose.armLPitch, _pose.armLRoll), squash);
        Place(_armR, Swing(_armR, _pose.armRPitch, _pose.armRRoll), squash);
        Place(_hand, Quaternion.identity, squash);
        Place(_legL, Swing(_legL, _pose.legL, 0f), squash);
        Place(_legR, Swing(_legR, _pose.legR, 0f), squash);
        Part[] tail = { _tail1, _tail2, _tail3 };
        for (int i = 0; i < tail.Length; i++)
        {
            Vector3 sp = _tailSprings[i].pos;
            float yaw = -Mathf.Clamp(sp.x, -tn.tailSwingMax, tn.tailSwingMax) + (tailWag + tailSway) * (0.6f + 0.4f * i);
            float pitch = Mathf.Clamp(sp.z, -tn.tailSwingMax, tn.tailSwingMax);
            Place(tail[i], Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, Vector3.right), squash);
        }
    }

    // Pitch swings the part forward (negative) or back about its joint; roll raises it out to the side of the body
    private static Quaternion Swing(Part part, float pitch, float roll) =>
        Quaternion.AngleAxis(roll * part.outward, Vector3.forward) * Quaternion.AngleAxis(pitch, Vector3.right);

    // Tilt of an upright part toward the spring's offset (x right, z forward, degrees)
    private static Quaternion Tilt(Vector3 s) => Quaternion.AngleAxis(-s.x, Vector3.forward) * Quaternion.AngleAxis(s.z, Vector3.right);

    // Ears tilt with the head's motion and flap up (y positive) on each side
    private static Quaternion EarTurn(Part ear, Vector3 s) =>
        Quaternion.AngleAxis(-s.x + ear.outward * s.y, Vector3.forward) * Quaternion.AngleAxis(s.z, Vector3.right);

    // A scale given along the frame's axes, expressed along the part's own axes (the importer may have turned them)
    private static Vector3 LocalAxes(Part p, Vector3 frameScale)
    {
        Vector3 result = Vector3.one;
        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = p.rest * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
            int j = Mathf.Abs(axis.x) >= Mathf.Abs(axis.y) && Mathf.Abs(axis.x) >= Mathf.Abs(axis.z) ? 0 : Mathf.Abs(axis.y) >= Mathf.Abs(axis.z) ? 1 : 2;
            result[i] = frameScale[j];
        }
        return result;
    }

    // Puts one part at its joint and turns it: the joint follows its parent part, the turn is composed in the frame on the rest turn
    private void Place(Part p, Quaternion delta, Vector3 squash)
    {
        p.cum = (p.parent != null ? p.parent.cum : Quaternion.identity) * delta;
        Vector3 pos;
        if (p.parent == null)
        {
            Vector3 local = p.onBody ? _body.restPos + Vector3.Scale(p.restPos - _body.restPos, squash) : p.restPos;
            pos = _frame.TransformPoint(local);
        }
        else
        {
            Vector3 offset = p.restPos - p.parent.restPos;
            if (p.parent.stretchAxisFrame != Vector3.zero)
                offset += p.parent.stretchAxisFrame * (Vector3.Dot(offset, p.parent.stretchAxisFrame) * p.parent.stretch);
            pos = p.parent.worldPos + _frame.TransformVector(p.parent.cum * offset);
        }
        p.worldPos = pos;
        p.t.SetPositionAndRotation(pos, _frame.rotation * p.cum * p.rest);

        if (p == _body) p.t.localScale = Vector3.Scale(p.restScale, LocalAxes(p, squash));
        else if (p.stretchAxisFrame != Vector3.zero) p.t.localScale = Vector3.Scale(p.restScale, Vector3.one + p.stretchAbs * p.stretch);
    }
}
