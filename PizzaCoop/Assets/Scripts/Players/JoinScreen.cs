using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// The join screen and the overlay over the split screen: each device presses Join to take the next free
/// seat (Cook, then Driver), the keyboard can take both, seats can be swapped and left, and Start begins
/// the run once both are filled. Also shows the countdown and the divider between the two views.
/// Styled to design/art/alpha-ui-style.md (paper panels, ink outlines). Esc (or B on a gamepad that holds no seat) goes
/// back to the main menu; after Retry the stored seats are refilled and the run starts by itself.
/// Implements story-004 (design/game-brief.md, MVP feature 1). Built in code with UI Toolkit; input is the Lobby map and the
/// Cancel action of the Menu map of Assets/Input/PizzaRushControls. It only reports who sits where; <see cref="GameRun"/> starts the run.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class JoinScreen : MonoBehaviour
{
    [Header("Input (Lobby map of Assets/Input/PizzaRushControls)")]
    [SerializeField] private InputActionReference _joinAction;
    [SerializeField] private InputActionReference _startAction;
    [SerializeField] private InputActionReference _swapAction;
    [SerializeField] private InputActionReference _leaveAction;
    [Tooltip("Cancel action of the Menu map: back to the main menu.")]
    [SerializeField] private InputActionReference _backAction;
    [Tooltip("Name of the main-menu scene.")]
    [SerializeField] private string _menuScene = "MainMenu";

    [Header("Text")]
    [SerializeField] private string _driverRole = "DRIVER";
    [SerializeField] private string _cookRole = "COOK";
    [SerializeField] private string _emptySeatText = "Press Space / A to join";
    [SerializeField] private string _keyboardText = "Keyboard";
    [SerializeField] private string _gamepadText = "Gamepad";
    [SerializeField] private string _driverControls = "Arrows steer  -  R-Shift handbrake  -  R-Ctrl boost\n(pad: stick, triggers, LB, RB)";
    [SerializeField] private string _cookControls = "WASD walk  -  E / Space / click to act\n(pad: stick + A)";
    [SerializeField] private string[] _howToLines =
    {
        "Serve the customers before they give up: faster means more points",
        "Driver: follow an arrow to a customer's beacon, slow down in its circle",
        "Cook: box what they ordered - their pizza must be in the rack",
    };
    [SerializeField] private string _seatHint = "Tab / Y swaps seats  -  Backspace / B leaves  -  Esc: main menu";
    [SerializeField] private string _waitingText = "Waiting for players...";
    [SerializeField] private string _oneSeatText = "One more player needed to start";
    [SerializeField] private string _readyText = "Both seats filled: Enter / Start to drive!";
    [SerializeField] private string _goText = "GO!";
    [Tooltip("Seconds the retry waits before it starts by itself (one frame of settling is enough).")]
    [SerializeField] private float _retryDelay = 0.2f;

    private readonly SeatAssignment _seats = new SeatAssignment();
    private VisualElement _lobby;
    private VisualElement _countdown;
    private Label _driverDevice, _cookDevice;
    private VisualElement _driverCard, _cookCard, _driverReady, _cookReady;
    private Label _status;
    private int _lastJoinFrame = -1;
    private bool _active;

    /// <summary>Who sits in which seat.</summary>
    public SeatAssignment Seats => _seats;

    /// <summary>Raised when a device pressed Start with both seats filled.</summary>
    public event System.Action StartRequested;

    private void Awake()
    {
        if (_joinAction == null || _startAction == null || _swapAction == null || _leaveAction == null || _backAction == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("JoinScreen: an input action or the panel settings are not assigned. Use the JoinScreen prefab (Assets/Prefabs/JoinScreen.prefab).", this);
            enabled = false;
        }
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        VisualElement divider = new VisualElement { pickingMode = PickingMode.Ignore };
        divider.style.position = Position.Absolute;
        divider.style.left = new Length(50f, LengthUnit.Percent);
        divider.style.marginLeft = -4f * UiTheme.Scale;
        divider.style.width = 8f * UiTheme.Scale;
        divider.style.top = 0f; divider.style.bottom = 0f;
        divider.style.backgroundColor = UiTheme.Ink;
        root.Add(divider);

        _lobby = UiTheme.Layer(root, new Color(0.118f, 0.102f, 0.169f, 0.86f));
        _lobby.style.alignItems = Align.Center;
        _lobby.style.justifyContent = Justify.Center;

        VisualElement title = UiTheme.OutlinedText(_lobby, "PIZZA RUSH", 84, UiTheme.Accent, true, 4f, TextAnchor.MiddleCenter);
        title.style.marginBottom = 14f * UiTheme.Scale;

        VisualElement cards = new VisualElement { pickingMode = PickingMode.Ignore };
        cards.style.flexDirection = FlexDirection.Row;
        _lobby.Add(cards);
        // Same order as the split screen: the cook's view is on the left, the driver's on the right
        Card(cards, _cookRole, _cookControls, UiTheme.Nav, out _cookCard, out _cookDevice, out _cookReady);
        Card(cards, _driverRole, _driverControls, UiTheme.Accent, out _driverCard, out _driverDevice, out _driverReady);

        VisualElement how = new VisualElement { pickingMode = PickingMode.Ignore };
        how.style.marginTop = 16f * UiTheme.Scale;
        foreach (string line in _howToLines) UiTheme.OutlinedText(how, line, UiTheme.SmallSize + 2, UiTheme.TextInverse, true, 2f, TextAnchor.MiddleCenter);
        _lobby.Add(how);
        Label hint = UiTheme.Text(null, _seatHint, UiTheme.SmallSize, UiTheme.Success, true, TextAnchor.MiddleCenter);
        hint.style.marginTop = 10f * UiTheme.Scale;
        _lobby.Add(hint);
        _status = UiTheme.Text(null, "", UiTheme.BodySize, UiTheme.TextInverse, true, TextAnchor.MiddleCenter);
        _status.style.marginTop = 10f * UiTheme.Scale;
        _lobby.Add(_status);

        _countdown = UiTheme.OutlinedText(root, "", 220, UiTheme.Success, true, 8f, TextAnchor.MiddleCenter);
        _countdown.style.position = Position.Absolute;
        _countdown.style.left = _countdown.style.right = 0f;
        _countdown.style.top = new Length(22f, LengthUnit.Percent);
        _countdown.style.display = DisplayStyle.None;

        _seats.Changed += Refresh;
        Refresh();
        SetLobbyActive(true);
        if (SeatMemory.RetryPending) StartCoroutine(AutoStart());
    }

    // Retry: put the stored devices back in their seats and start, as if both had pressed Start
    private IEnumerator AutoStart()
    {
        yield return new WaitForSecondsRealtime(_retryDelay);
        if (SeatMemory.Restore(_seats)) StartRequested?.Invoke();
    }

    // Run-and-observe hook (ScreenshotOnArg --ui run): hides the lobby so the HUD can be photographed
    private void DebugShow(string screen)
    {
        if (screen == "run") { SetLobbyActive(false); ShowCountdown("3"); }
    }

    private void OnDisable()
    {
        if (_active) SetLobbyActive(false);
    }

    private void OnDestroy() => _seats.Changed -= Refresh;

    /// <summary>Turns the lobby (its screen and its input) on or off.</summary>
    public void SetLobbyActive(bool active)
    {
        if (active == _active) return;
        _active = active;
        _lobby.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        InputActionReference[] all = { _joinAction, _startAction, _swapAction, _leaveAction, _backAction };
        if (active)
        {
            _joinAction.action.performed += OnJoin;
            _startAction.action.performed += OnStart;
            _swapAction.action.performed += OnSwap;
            _leaveAction.action.performed += OnLeave;
            _backAction.action.performed += OnBack;
            foreach (InputActionReference a in all) a.action.Enable();
        }
        else
        {
            _joinAction.action.performed -= OnJoin;
            _startAction.action.performed -= OnStart;
            _swapAction.action.performed -= OnSwap;
            _leaveAction.action.performed -= OnLeave;
            _backAction.action.performed -= OnBack;
            foreach (InputActionReference a in all) a.action.Disable();
        }
    }

    /// <summary>Shows a big number (or word) over the views.</summary>
    public void ShowCountdown(string text)
    {
        UiTheme.SetOutlined(_countdown, text);
        _countdown.style.display = DisplayStyle.Flex;
        if (!GameSettings.ReduceEffects)
        {
            float start = Time.unscaledTime;
            _countdown.schedule.Execute(() =>
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.25f);
                float s = Mathf.Lerp(1.35f, 1f, t);
                _countdown.style.scale = new Scale(new Vector3(s, s, 1f));
            }).Every(16).Until(() => Time.unscaledTime - start > 0.3f);
        }
    }

    /// <summary>Shows the GO message.</summary>
    public void ShowGo() => ShowCountdown(_goText);

    /// <summary>Hides the countdown message.</summary>
    public void HideCountdown() => _countdown.style.display = DisplayStyle.None;

    private void OnJoin(InputAction.CallbackContext context)
    {
        InputDevice device = context.control.device;
        // A keyboard can take both seats, a gamepad only one
        if (_seats.TryJoin(device.deviceId, device is Keyboard)) { _lastJoinFrame = Time.frameCount; AudioDirector.Play(Sfx.UiSelect); }
    }

    private void OnStart(InputAction.CallbackContext context)
    {
        // Only a seated device starts, and the press that filled the last seat is not also the press that starts
        if (_seats.IsFull && Time.frameCount != _lastJoinFrame && _seats.SeatOf(context.control.device.deviceId).HasValue)
            StartRequested?.Invoke();
    }

    private void OnSwap(InputAction.CallbackContext context)
    {
        if (_seats.SeatOf(context.control.device.deviceId).HasValue) { _seats.Swap(); AudioDirector.Play(Sfx.UiToggle); }
    }

    private void OnLeave(InputAction.CallbackContext context)
    {
        if (_seats.Leave(context.control.device.deviceId)) AudioDirector.Play(Sfx.UiBack);
    }

    // Esc always goes back; B on a gamepad that holds a seat leaves the seat instead (handled by OnLeave)
    private void OnBack(InputAction.CallbackContext context)
    {
        InputDevice device = context.control.device;
        if (device is Gamepad && _seats.SeatOf(device.deviceId).HasValue) return;
        SeatMemory.Clear();
        SceneManager.LoadScene(_menuScene);
    }

    private void Refresh()
    {
        Show(_driverDevice, _driverCard, _driverReady, _seats.DeviceIn(Seat.Driver));
        Show(_cookDevice, _cookCard, _cookReady, _seats.DeviceIn(Seat.Cook));
        int filled = (_seats.DeviceIn(Seat.Driver).HasValue ? 1 : 0) + (_seats.DeviceIn(Seat.Cook).HasValue ? 1 : 0);
        _status.text = _seats.IsFull ? _readyText : filled == 1 ? _oneSeatText : _waitingText;
        _status.style.color = _seats.IsFull ? UiTheme.Success : UiTheme.TextInverse;
    }

    private void Show(Label device, VisualElement card, VisualElement ready, int? id)
    {
        device.text = DeviceText(id);
        card.style.backgroundColor = id.HasValue ? UiTheme.Panel : UiTheme.PanelAlt;
        ready.style.display = id.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private string DeviceText(int? id)
    {
        if (!id.HasValue) return _emptySeatText;
        InputDevice device = InputSystem.GetDeviceById(id.Value);
        if (device is Keyboard) return _keyboardText;
        if (device is Gamepad pad) return _gamepadText + " " + (System.Linq.Enumerable.ToList(Gamepad.all).IndexOf(pad) + 1);
        return device != null ? device.displayName : "?";
    }

    private void Card(VisualElement parent, string role, string controls, Color roleColor, out VisualElement face, out Label device, out VisualElement ready)
    {
        face = UiTheme.MakePanel(parent, out VisualElement holder, 420f, 28f, 8f, UiTheme.PanelAlt);
        holder.style.marginLeft = holder.style.marginRight = 14f * UiTheme.Scale;
        face.style.flexGrow = 1f;   // both cards are as tall as the taller one
        face.style.alignItems = Align.Center;
        UiTheme.OutlinedText(face, role, UiTheme.H1Size, roleColor, true, 3f, TextAnchor.MiddleCenter);
        device = UiTheme.Text(face, "", UiTheme.BodySize - 2, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        device.style.marginTop = 6f * UiTheme.Scale;
        ready = UiParts.Pill(face, "READY", UiTheme.Success, UiTheme.Ink, 22);
        ready.style.marginTop = 8f * UiTheme.Scale;
        ready.style.display = DisplayStyle.None;
        Label c = UiTheme.Text(face, controls, UiTheme.SmallSize - 4, UiTheme.Ink, false, TextAnchor.MiddleCenter);
        c.style.marginTop = 10f * UiTheme.Scale;
    }
}
