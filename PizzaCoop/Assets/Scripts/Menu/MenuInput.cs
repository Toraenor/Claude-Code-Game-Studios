using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Drives a <see cref="UiNav"/> from the Menu map of Assets/Input/PizzaRushControls: any keyboard, gamepad or the
/// mouse can navigate (design/ux/alpha-player-flow.md section 2). Up/down move with key repeat, left/right adjust,
/// Submit confirms, Cancel goes back; hovering a row focuses it and a click confirms it. Lives on the same prefab as
/// the screen that owns the menu; the screen sets <see cref="Nav"/> whenever its visible menu changes.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class MenuInput : MonoBehaviour
{
    [Header("Input (Menu map of Assets/Input/PizzaRushControls)")]
    [SerializeField] private InputActionReference _navigate;
    [SerializeField] private InputActionReference _submit;
    [SerializeField] private InputActionReference _cancel;
    [Header("Feel")]
    [Tooltip("Seconds before a held direction repeats.")]
    [SerializeField] private float _repeatDelay = 0.4f;
    [Tooltip("Seconds between repeats once repeating.")]
    [SerializeField] private float _repeatRate = 0.12f;
    [Tooltip("Dead zone of the navigation stick.")]
    [SerializeField] private float _deadZone = 0.55f;

    private UiNav _nav;
    private Vector2Int _held;
    private float _nextRepeat;
    private Vector2 _lastMouse = new Vector2(-1f, -1f);   // (-1,-1): not read yet, so the first frame is not a "move"
    private bool _active;
    private int _ignoreFrames;

    /// <summary>The menu currently receiving input (null = none).</summary>
    public UiNav Nav
    {
        get => _nav;
        set
        {
            if (_nav != null) _nav.Sound -= PlaySound;
            _nav = value;
            if (_nav != null) _nav.Sound += PlaySound;
            _held = Vector2Int.zero;
            _ignoreFrames = 1;   // the press that opened this menu must not also confirm in it
        }
    }

    private void Awake()
    {
        if (_navigate == null || _submit == null || _cancel == null)
        {
            Debug.LogError("MenuInput: a Menu-map action is not assigned. Use the screen's prefab from Assets/Prefabs.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (_navigate == null) return;
        _navigate.action.Enable(); _submit.action.Enable(); _cancel.action.Enable();
        _active = true;
        _ignoreFrames = 1;
    }

    private void OnDisable()
    {
        if (!_active) return;
        // The Menu-map actions are shared by every menu screen: another screen may rely on them, so they stay enabled
        // (each MenuInput re-enables them below). Disabling here silently killed Cancel in the pause menu.
        _active = false;
    }

    private static void PlaySound(Sfx sfx) => AudioDirector.Play(sfx, 0.8f);

    private void Update()
    {
        if (_nav == null) return;
        if (!_cancel.action.enabled) { _navigate.action.Enable(); _submit.action.Enable(); _cancel.action.Enable(); }
        if (_ignoreFrames > 0) { _ignoreFrames--; return; }

        Vector2 stick = _navigate.action.ReadValue<Vector2>();
        Vector2Int dir = Mathf.Abs(stick.y) >= _deadZone ? new Vector2Int(0, stick.y > 0f ? 1 : -1)
            : Mathf.Abs(stick.x) >= _deadZone ? new Vector2Int(stick.x > 0f ? 1 : -1, 0) : Vector2Int.zero;
        if (dir != _held)
        {
            _held = dir;
            _nextRepeat = Time.unscaledTime + _repeatDelay;
            if (dir != Vector2Int.zero) Step(dir);
        }
        else if (dir != Vector2Int.zero && Time.unscaledTime >= _nextRepeat)
        {
            _nextRepeat = Time.unscaledTime + _repeatRate;
            Step(dir);
        }

        if (_submit.action.WasPressedThisFrame()) _nav.ConfirmFocused();
        if (_cancel.action.WasPressedThisFrame()) _nav.Cancel();
        Mouse();
    }

    private void Step(Vector2Int dir)
    {
        if (dir.y != 0) _nav.Move(-dir.y);   // up = previous row
        else _nav.Sideways(dir.x);   // a value row changes; on a grid of cards, the next card
    }

    private void Mouse()
    {
        Mouse mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return;
        IPanel panel = GetComponent<UIDocument>().rootVisualElement.panel;
        if (panel == null) return;
        Vector2 screen = mouse.position.ReadValue();
        Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
        bool moved = _lastMouse.x >= 0f && (screen - _lastMouse).sqrMagnitude > 4f;
        _lastMouse = screen;
        int hit = _nav.Hit(point);
        if (moved && hit >= 0) _nav.SetIndex(hit);
        if (mouse.leftButton.wasPressedThisFrame && hit >= 0)
        {
            _nav.SetIndex(hit, false);
            _nav.ConfirmFocused();
        }
        else if (mouse.rightButton.wasPressedThisFrame) _nav.Cancel();
    }
}
