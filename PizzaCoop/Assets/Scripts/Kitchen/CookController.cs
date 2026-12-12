using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The cook: walks the kitchen floor (Move), cannot pass through stations or walls, and does the one
/// contextual action the kitchen offers when Act is pressed. A child of the Kitchen; works in
/// kitchen-local metres, so it rides along with the truck body.
/// Implements story-003 (design/game-brief.md, MVP feature 5).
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
    private Vector2 _velocity;

    /// <summary>Position on the kitchen floor (kitchen-local x, z).</summary>
    public Vector2 Position => new Vector2(transform.localPosition.x, transform.localPosition.z);
    /// <summary>Unit direction the cook faces (kitchen-local x, z).</summary>
    public Vector2 Facing { get; private set; } = Vector2.up;
    /// <summary>What the act button does right now, or null.</summary>
    public KitchenAction? Current { get; private set; }
    /// <summary>While true the cook ignores walk and act input (the start countdown, story 004).</summary>
    public bool ControlLocked { get; set; }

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
        if (_moveAction == null || _actAction == null) return;
        _moveAction.action.Disable();
        _actAction.action.Disable();
    }

    private void Update()
    {
        if (!_kitchen.enabled) return;
        KitchenTuning tuning = _kitchen.Tuning;
        float dt = Time.deltaTime;

        Vector2 input = ControlLocked ? Vector2.zero : Vector2.ClampMagnitude(_moveAction.action.ReadValue<Vector2>(), 1f);
        _velocity = Vector2.MoveTowards(_velocity, input * tuning.walkSpeed, tuning.walkAccel * dt);
        Vector2 position = _kitchen.PushOut(Position + _velocity * dt, tuning.cookRadius);
        transform.localPosition = new Vector3(position.x, 0f, position.y);
        if (input.sqrMagnitude > 0.01f)
        {
            Facing = input.normalized;
            _model.localRotation = Quaternion.LookRotation(new Vector3(Facing.x, 0f, Facing.y));
        }

        Current = _kitchen.Plan(position);
        if (!ControlLocked && _actAction.action.WasPressedThisFrame() && Current?.Run != null)
        {
            Current.Value.Run();
            Current = _kitchen.Plan(position);
        }
    }
}
