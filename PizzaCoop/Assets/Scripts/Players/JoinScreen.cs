using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// The join screen and the overlay over the split screen: each device presses Join to take the next free
/// seat (Driver, then Cook), the keyboard can take both, seats can be swapped and left, and Start begins
/// the run once both are filled. Also shows the countdown and the divider between the two views.
/// Implements story-004 (design/game-brief.md, MVP feature 1), ported from the title scene of
/// prototypes/pizza-rush-2/index.html. Built in code with UI Toolkit; input is the Lobby map of
/// Assets/Input/PizzaRushControls. It only reports who sits where; <see cref="GameRun"/> starts the run.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class JoinScreen : MonoBehaviour
{
    [Header("Input (Lobby map of Assets/Input/PizzaRushControls)")]
    [SerializeField] private InputActionReference _joinAction;
    [SerializeField] private InputActionReference _startAction;
    [SerializeField] private InputActionReference _swapAction;
    [SerializeField] private InputActionReference _leaveAction;

    [Header("Text")]
    [SerializeField] private string _title = "PIZZA RUSH";
    [SerializeField] private string _subtitle = "one drives  -  one cooks  -  the road decides";
    [SerializeField] private string _driverRole = "DRIVER";
    [SerializeField] private string _cookRole = "COOK";
    [SerializeField] private string _emptySeatText = "Press Space / A to join";
    [SerializeField] private string _keyboardText = "Keyboard";
    [SerializeField] private string _gamepadText = "Gamepad";
    [SerializeField] private string[] _controlLines =
    {
        "Driver: arrows, R-Shift handbrake, R-Ctrl boost (or left stick + triggers, LB handbrake, RB boost)",
        "Cook: WASD to walk, E / Space / click to act (or left stick + A)",
    };
    [Tooltip("What the game is about, shown under the control lines.")]
    [SerializeField] private string[] _howToLines =
    {
        "Deliver 6 pizzas before the clock runs out",
        "Driver: follow the arrow to the pink beacon, slow down in its circle to deliver",
        "Cook: box pizzas into the rack - no boxed pizza, no delivery",
    };
    [SerializeField] private string _seatHint = "Tab / Y swaps seats  -  Backspace / B leaves";
    [SerializeField] private string _waitingText = "Waiting for players...";
    [SerializeField] private string _readyText = "Both seats filled: Enter / Start to drive!";
    [SerializeField] private string _goText = "GO!";

    [Header("Look")]
    [SerializeField] private int _titleSize = 72;
    [SerializeField] private int _subtitleSize = 22;
    [SerializeField] private int _roleSize = 28;
    [SerializeField] private int _deviceSize = 20;
    [SerializeField] private int _lineSize = 18;
    [SerializeField] private int _statusSize = 30;
    [SerializeField] private int _countdownSize = 120;
    [SerializeField] private float _cardWidth = 300f;
    [SerializeField] private float _cardHeight = 120f;
    [SerializeField] private float _cardGap = 40f;
    [SerializeField] private Color _backColor = new Color(0.11f, 0.07f, 0.09f, 0.82f);
    [SerializeField] private Color _cardColor = new Color(1f, 0.95f, 0.86f);
    [SerializeField] private Color _textColor = new Color(1f, 0.95f, 0.86f);
    [SerializeField] private Color _titleColor = new Color(1f, 0.7f, 0.28f);
    [SerializeField] private Color _driverColor = new Color(0.82f, 0.25f, 0.18f);
    [SerializeField] private Color _cookColor = new Color(0.16f, 0.44f, 0.54f);
    [SerializeField] private Color _emptyColor = new Color(0.48f, 0.42f, 0.35f);
    [SerializeField] private Color _readyColor = new Color(0.49f, 1f, 0.54f);
    [SerializeField] private Color _deviceColor = new Color(0.11f, 0.07f, 0.09f);

    [Header("Divider between the two views")]
    [SerializeField] private float _dividerWidth = 6f;
    [SerializeField] private Color _dividerColor = new Color(0.11f, 0.07f, 0.09f);

    private readonly SeatAssignment _seats = new SeatAssignment();
    private VisualElement _lobby;
    private Label _countdown;
    private Label _driverDevice;
    private Label _cookDevice;
    private Label _status;
    private int _lastJoinFrame = -1;
    private bool _active;

    /// <summary>Who sits in which seat.</summary>
    public SeatAssignment Seats => _seats;

    /// <summary>Raised when a device pressed Start with both seats filled.</summary>
    public event System.Action StartRequested;

    private void Awake()
    {
        if (_joinAction == null || _startAction == null || _swapAction == null || _leaveAction == null || GetComponent<UIDocument>().panelSettings == null)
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

        VisualElement divider = Box(root, _dividerColor);
        divider.style.position = Position.Absolute;
        divider.style.left = new Length(50f, LengthUnit.Percent);
        divider.style.marginLeft = -_dividerWidth / 2f;
        divider.style.width = _dividerWidth;
        divider.style.top = 0f;
        divider.style.bottom = 0f;

        _lobby = Box(root, _backColor);
        _lobby.style.position = Position.Absolute;
        _lobby.style.left = _lobby.style.right = _lobby.style.top = _lobby.style.bottom = 0f;
        _lobby.style.alignItems = Align.Center;
        _lobby.style.justifyContent = Justify.Center;
        _lobby.Add(Text(_title, _titleSize, _titleColor));
        _lobby.Add(Text(_subtitle, _subtitleSize, _textColor));

        VisualElement cards = new VisualElement { pickingMode = PickingMode.Ignore };
        cards.style.flexDirection = FlexDirection.Row;
        cards.style.marginTop = cards.style.marginBottom = _cardGap;
        _lobby.Add(cards);
        // Same order as the split screen: the cook's view is on the left, the driver's on the right
        _cookDevice = Card(cards, _cookRole, _cookColor, 0f);
        _driverDevice = Card(cards, _driverRole, _driverColor, _cardGap);

        foreach (string line in _controlLines) _lobby.Add(Text(line, _lineSize, _textColor));
        for (int i = 0; i < _howToLines.Length; i++)
        {
            Label how = Text(_howToLines[i], _lineSize, _titleColor);
            if (i == 0) how.style.marginTop = _cardGap / 2f;
            _lobby.Add(how);
        }
        Label hint = Text(_seatHint, _lineSize, _textColor);
        hint.style.marginTop = _cardGap / 2f;
        _lobby.Add(hint);
        _status = Text("", _statusSize, _textColor);
        _status.style.marginTop = _cardGap;
        _lobby.Add(_status);

        _countdown = Text("", _countdownSize, _titleColor);
        _countdown.style.position = Position.Absolute;
        _countdown.style.left = _countdown.style.right = 0f;
        _countdown.style.top = new Length(30f, LengthUnit.Percent);
        _countdown.style.display = DisplayStyle.None;
        root.Add(_countdown);

        _seats.Changed += Refresh;
        Refresh();
        SetLobbyActive(true);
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
        if (active)
        {
            _joinAction.action.performed += OnJoin;
            _startAction.action.performed += OnStart;
            _swapAction.action.performed += OnSwap;
            _leaveAction.action.performed += OnLeave;
            _joinAction.action.Enable();
            _startAction.action.Enable();
            _swapAction.action.Enable();
            _leaveAction.action.Enable();
        }
        else
        {
            _joinAction.action.performed -= OnJoin;
            _startAction.action.performed -= OnStart;
            _swapAction.action.performed -= OnSwap;
            _leaveAction.action.performed -= OnLeave;
            _joinAction.action.Disable();
            _startAction.action.Disable();
            _swapAction.action.Disable();
            _leaveAction.action.Disable();
        }
    }

    /// <summary>Shows a big number (or word) over the views.</summary>
    public void ShowCountdown(string text)
    {
        _countdown.text = text;
        _countdown.style.display = DisplayStyle.Flex;
    }

    /// <summary>Shows the GO message.</summary>
    public void ShowGo() => ShowCountdown(_goText);

    /// <summary>Hides the countdown message.</summary>
    public void HideCountdown() => _countdown.style.display = DisplayStyle.None;

    private void OnJoin(InputAction.CallbackContext context)
    {
        InputDevice device = context.control.device;
        // A keyboard can take both seats, a gamepad only one
        if (_seats.TryJoin(device.deviceId, device is Keyboard)) _lastJoinFrame = Time.frameCount;
    }

    private void OnStart(InputAction.CallbackContext context)
    {
        // Only a seated device starts, and the press that filled the last seat is not also the press that starts
        if (_seats.IsFull && Time.frameCount != _lastJoinFrame && _seats.SeatOf(context.control.device.deviceId).HasValue)
            StartRequested?.Invoke();
    }

    private void OnSwap(InputAction.CallbackContext context)
    {
        if (_seats.SeatOf(context.control.device.deviceId).HasValue) _seats.Swap();
    }

    private void OnLeave(InputAction.CallbackContext context) => _seats.Leave(context.control.device.deviceId);

    private void Refresh()
    {
        _driverDevice.text = DeviceText(_seats.DeviceIn(Seat.Driver));
        _cookDevice.text = DeviceText(_seats.DeviceIn(Seat.Cook));
        _driverDevice.style.color = _seats.DeviceIn(Seat.Driver).HasValue ? _deviceColor : _emptyColor;
        _cookDevice.style.color = _seats.DeviceIn(Seat.Cook).HasValue ? _deviceColor : _emptyColor;
        _status.text = _seats.IsFull ? _readyText : _waitingText;
        _status.style.color = _seats.IsFull ? _readyColor : _textColor;
    }

    private string DeviceText(int? id)
    {
        if (!id.HasValue) return _emptySeatText;
        InputDevice device = InputSystem.GetDeviceById(id.Value);
        if (device is Keyboard) return _keyboardText;
        if (device is Gamepad pad) return _gamepadText + " " + (System.Linq.Enumerable.ToList(Gamepad.all).IndexOf(pad) + 1);
        return device != null ? device.displayName : "?";
    }

    private Label Card(VisualElement parent, string role, Color roleColor, float leftMargin)
    {
        VisualElement card = Box(parent, _cardColor);
        card.style.width = _cardWidth;
        card.style.height = _cardHeight;
        card.style.marginLeft = leftMargin;
        card.style.alignItems = Align.Center;
        card.style.justifyContent = Justify.SpaceAround;
        card.style.borderTopLeftRadius = card.style.borderTopRightRadius = card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 16f;
        card.Add(Text(role, _roleSize, roleColor));
        Label device = Text("", _deviceSize, _deviceColor);
        card.Add(device);
        return device;
    }

    private static VisualElement Box(VisualElement parent, Color color)
    {
        VisualElement box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.backgroundColor = color;
        parent.Add(box);
        return box;
    }

    private static Label Text(string text, int size, Color color)
    {
        Label label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.color = color;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        return label;
    }
}
