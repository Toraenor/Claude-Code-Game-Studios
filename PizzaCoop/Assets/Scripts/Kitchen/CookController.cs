using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The cook: walks the kitchen floor (Move), cannot pass through stations or walls, and does the one
/// contextual action the kitchen offers when Act is pressed. A child of the Kitchen; works in
/// kitchen-local metres, so it rides along with the truck body.
/// Implements story-003 (design/game-brief.md, MVP feature 5). Story 005 (MVP feature 3): the truck's pushes
/// (<see cref="Jolt"/>) slide, stumble and throw the cook.
/// </summary>
public class CookController : MonoBehaviour
{
    [Header("Input (Cook map of Assets/Input/PizzaRushControls)")]
    [Tooltip("Vector2: walk.")]
    [SerializeField] private InputActionReference _moveAction;
    [Tooltip("Button: do what the prompt says.")]
    [SerializeField] private InputActionReference _actAction;
    [Tooltip("Turned to face the walking direction.")]
    [SerializeField] private Transform _model;

    private Kitchen _kitchen;
    // The cook stands on the floor when the height is within this (m)
    private const float GroundTolerance = 0.001f;

    private Vector2 _velocity;
    private float _height;
    private float _verticalSpeed;
    private float _stumbleLeft;

    /// <summary>Position on the kitchen floor (kitchen-local x, z).</summary>
    public Vector2 Position => new Vector2(transform.localPosition.x, transform.localPosition.z);
    /// <summary>Velocity on the kitchen floor in m/s (walking plus whatever the truck threw into the cook).</summary>
    public Vector2 Velocity => _velocity;
    /// <summary>Height of the cook's feet above the kitchen floor in metres (above 0 when thrown into the air).</summary>
    public float Height => _height;
    /// <summary>True when the cook is on the floor and not stumbling: only then can they walk and act.</summary>
    public bool InControl => _height <= GroundTolerance && _stumbleLeft <= 0f;
    /// <summary>Unit direction the cook faces (kitchen-local x, z).</summary>
    public Vector2 Facing { get; private set; } = Vector2.up;
    /// <summary>What the act button does right now, or null.</summary>
    public KitchenAction? Current { get; private set; }
    /// <summary>While true the cook ignores walk and act input (the start countdown, story 004).</summary>
    public bool ControlLocked { get; set; }
    /// <summary>The station, machine or item highlighted as what the act button would use, or null.</summary>
    public Transform Highlighted => _highlight.Target;

    private readonly GlowHighlight _highlight = new GlowHighlight();

    private void Awake()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        if (_kitchen == null || _moveAction == null || _actAction == null || _model == null)
        {
            Debug.LogError("CookController: the kitchen, input actions or model are missing. Use the Cook prefab (Assets/Prefabs/Cook.prefab) inside the Kitchen prefab.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (_moveAction == null || _actAction == null) return;
        _moveAction.action.Enable();
        _actAction.action.Enable();
    }

    private void OnDisable()
    {
        _highlight.Clear();
        if (_moveAction == null || _actAction == null) return;
        _moveAction.action.Disable();
        _actAction.action.Disable();
    }

    /// <summary>
    /// The truck's push for one fixed step (ported from the cook part of kitchenStep() in the reference build).
    /// <paramref name="push"/> is the velocity change (x right, y up, z forward) and <paramref name="horizontal"/> the
    /// horizontal push in m/s^2. A cook with feet planted shrugs off a small push, slides under a bigger one,
    /// stumbles (loses control briefly) under a big one, and is thrown into the air by a drop of the floor. What they
    /// hold is only knocked out of their hands by an obstacle or a crash (<see cref="KitchenPhysics.Knock"/>).
    /// </summary>
    public void Jolt(Vector3 push, float horizontal, float dt)
    {
        KitchenPhysicsTuning t = _kitchen.Physics.Tuning;
        if (horizontal > t.stumbleJolt && _stumbleLeft <= 0f)
        {
            _stumbleLeft = t.stumbleSeconds;
            _kitchen.Say("Whoa-oa!", false);
        }
        _stumbleLeft = Mathf.Max(0f, _stumbleLeft - dt);

        Vector2 sideways = new Vector2(push.x, push.z);
        if (!InControl) _velocity += sideways;
        else if (horizontal > t.cookGrip) _velocity += sideways * t.cookGripShare;

        _verticalSpeed += push.y - t.gravity * dt;
        _height += _verticalSpeed * dt;
        // The head meets the ceiling: the cook is sent back down
        float highest = t.ceilingHeight - t.cookHeight;
        if (_height > highest)
        {
            _height = highest;
            if (_verticalSpeed > 0f) _verticalSpeed = -_verticalSpeed * t.cookCeilingBounce;
        }
        if (_height <= 0f)
        {
            float impact = -_verticalSpeed;
            _height = 0f;
            _verticalSpeed = impact > t.cookBounceMinSpeed ? impact * t.cookBounce : 0f;
        }
    }

    private void Update()
    {
        if (!_kitchen.enabled) return;
        KitchenTuning tuning = _kitchen.Tuning;
        float dt = Time.deltaTime;

        KitchenPhysicsTuning physics = _kitchen.Physics.Tuning;
        bool control = InControl;
        Vector2 input = ControlLocked ? Vector2.zero : Vector2.ClampMagnitude(_moveAction.action.ReadValue<Vector2>(), 1f);
        if (control) _velocity = Vector2.MoveTowards(_velocity, input * tuning.walkSpeed, tuning.walkAccel * dt);
        else if (_height <= GroundTolerance) _velocity = Vector2.MoveTowards(_velocity, Vector2.zero, physics.cookSlide * dt);
        Vector2 wanted = Position + _velocity * dt;
        Vector2 position = _kitchen.PushOut(wanted, tuning.cookRadius);
        // Whatever pushed the cook out of a wall or a station also turns their speed back
        Vector2 pushedOut = position - wanted;
        if (pushedOut.sqrMagnitude > 0f)
        {
            Vector2 normal = pushedOut.normalized;
            float into = Vector2.Dot(_velocity, normal);
            if (into < 0f) _velocity -= (1f + physics.cookCollisionBounce) * into * normal;
        }
        transform.localPosition = new Vector3(position.x, _height, position.y);
        if (control && input.sqrMagnitude > 0.01f)
        {
            Facing = input.normalized;
            _model.localRotation = Quaternion.LookRotation(new Vector3(Facing.x, 0f, Facing.y));
        }

        Current = _kitchen.Plan(position, Facing);
        if (control && !ControlLocked && _actAction.action.WasPressedThisFrame() && Current?.Run != null)
        {
            Current.Value.Run();
            Current = _kitchen.Plan(position, Facing);
        }
    }

    // After every Update, so the highlight follows whatever set Current this frame and wins over any tint set on the
    // same renderers. Only what pressing act would do something to is highlighted (the user's request of 2026-12-20,
    // in place of the text prompt).
    private void LateUpdate()
    {
        if (!_kitchen.enabled)
        {
            _highlight.Clear();
            return;
        }
        KitchenTuning tuning = _kitchen.Tuning;
        KitchenAction? action = Current;
        _highlight.Show(action?.Run != null ? action.Value.Target : null, tuning.highlightGlow);
    }
}
