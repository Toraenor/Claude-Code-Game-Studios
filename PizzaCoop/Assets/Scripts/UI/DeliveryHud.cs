using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The driver's HUD in the city (story-008, design/game-brief.md MVP feature 4): speed, timer, delivery counter,
/// an arrow to the active destination (at the screen edge when it is off screen or behind) with its distance, a small
/// dim preview of the next destination, the "delivered" sign and the "no pizza" message, plus the Rush bar.
/// Built in code with UI Toolkit; it only reads the run, never changes it. The arrow is projected with the
/// driver's chase camera (a scene link), never Camera.main, because the screen is split.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[DefaultExecutionOrder(100)]   // after the chase camera has moved, so the arrow does not lag a frame
public class DeliveryHud : MonoBehaviour
{
    [Tooltip("Scene link: the delivery run to show.")]
    [SerializeField] private DeliveryRun _run;
    [Tooltip("Scene link: the driver's chase camera (not Camera.main).")]
    [SerializeField] private Camera _camera;

    [Header("Text")]
    [SerializeField] private string _speedFormat = "{0} km/h";
    [SerializeField] private string _timeFormat = "{0}:{1:00}";
    [Tooltip("{0} = deliveries made, {1} = deliveries in the run.")]
    [SerializeField] private string _counterFormat = "DELIVERED {0} / {1}";
    [SerializeField] private string _distanceFormat = "{0} m";
    [SerializeField] private string _nextFormat = "NEXT {0} m";
    [Tooltip("{0} = seconds added for the next trip.")]
    [SerializeField] private string _deliveredFormat = "DELIVERED!  +{0}s";
    [SerializeField] private string _deliveredLastText = "ALL DELIVERED!";
    [SerializeField] private string _noPizzaText = "NO PIZZA IN THE RACK!";
    [SerializeField] private string _slowDownText = "SLOW DOWN!";
    [SerializeField] private int _readoutSize = 36;
    [SerializeField] private int _messageSize = 56;
    [SerializeField] private int _distanceSize = 30;
    [SerializeField] private int _nextSize = 20;

    [Header("Colours")]
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _warningColor = new Color(1f, 0.35f, 0.25f);
    [SerializeField] private Color _arrowColor = new Color(1f, 0.85f, 0.15f);
    [SerializeField] private Color _nextArrowColor = new Color(1f, 0.85f, 0.15f, 0.45f);
    [SerializeField] private Color _deliveredColor = new Color(0.45f, 1f, 0.55f);
    [Tooltip("Time left (s) at or below which the clock turns to the warning colour.")]
    [SerializeField] private float _warningSeconds = 20f;

    [Header("Arrow")]
    [SerializeField] private float _arrowSize = 64f;
    [SerializeField] private float _nextArrowSize = 28f;
    [Tooltip("Distance (px) kept between the arrow and the view's edge; room for the distance text below it.")]
    [SerializeField] private float _edgeMargin = 80f;
    [Tooltip("Height above the destination's ground point the arrow aims at (m).")]
    [SerializeField] private float _aimHeight = 12f;
    [Tooltip("Pixels the arrow hovers above the destination when it is on screen.")]
    [SerializeField] private float _hoverOffset = 70f;

    [Header("How to play")]
    [Tooltip("Lines shown over the road at the start of the run, explaining the deliveries.")]
    [SerializeField] private string[] _howToLines =
    {
        "DELIVER PIZZAS BEFORE TIME RUNS OUT",
        "Follow the arrow to the pink beacon",
        "Slow down inside the circle to hand over a boxed pizza",
    };
    [Tooltip("Seconds the how-to lines stay after the run starts (they go early at the first delivery).")]
    [SerializeField] private float _howToSeconds = 9f;

    [Header("Signs")]
    [Tooltip("Seconds the delivered message and flash stay.")]
    [SerializeField] private float _deliveredSeconds = 1.6f;
    [SerializeField] private float _flashSeconds = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float _flashAlpha = 0.35f;

    [Header("Rush meter (story 009)")]
    [SerializeField] private RushBarStyle _rushStyle = new RushBarStyle();

    [Header("Layout")]
    [SerializeField] private float _margin = 24f;
    [Tooltip("Metres per second to km/h.")]
    [SerializeField] private float _speedUnitFactor = 3.6f;

    private VisualElement _root;
    private Label _speedLabel;
    private Label _timeLabel;
    private Label _counterLabel;
    private Label _messageLabel;
    private VisualElement _howTo;
    private float _runStartedAt = -1f;
    private Label _nextLabel;
    private VisualElement _arrowBox;
    private VisualElement _arrow;
    private Label _distanceLabel;
    private VisualElement _nextArrow;
    private VisualElement _flash;
    private RushBarView _rushView;
    private int _shownSpeed = int.MinValue;
    private int _shownSeconds = int.MinValue;
    private int _shownMetres = int.MinValue;
    private int _shownNextMetres = int.MinValue;
    private float _signUntil = -1f;
    private float _signSeconds;
    private string _signText = "";

    private void Awake()
    {
        if (_run == null || _camera == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("DeliveryHud: the run, the driver camera or the panel settings are not assigned. Use the DeliveryHud prefab (Assets/Prefabs/DeliveryHud.prefab) and link the delivery run and the driver camera in the scene.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        _root = GetComponent<UIDocument>().rootVisualElement;
        _root.Clear();
        _root.style.flexGrow = 1f;
        _root.pickingMode = PickingMode.Ignore;

        _flash = new VisualElement { pickingMode = PickingMode.Ignore };
        Fill(_flash);
        _flash.style.backgroundColor = new Color(_deliveredColor.r, _deliveredColor.g, _deliveredColor.b, 0f);
        _root.Add(_flash);

        _speedLabel = MakeLabel(_readoutSize, _textColor);
        _speedLabel.style.position = Position.Absolute;
        _speedLabel.style.left = _margin;
        _speedLabel.style.top = _margin;
        _root.Add(_speedLabel);

        _timeLabel = MakeLabel(_readoutSize, _textColor);
        _timeLabel.style.position = Position.Absolute;
        _timeLabel.style.right = _margin;
        _timeLabel.style.top = _margin;
        _root.Add(_timeLabel);

        // Top centre: the counter, and under it the next destination's preview
        _counterLabel = MakeLabel(_readoutSize, _textColor);
        _counterLabel.style.position = Position.Absolute;
        _counterLabel.style.left = 0f;
        _counterLabel.style.right = 0f;
        _counterLabel.style.top = _margin + _readoutSize * 1.4f;
        _counterLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        _root.Add(_counterLabel);

        _nextArrow = MakeArrow(_nextArrowSize, _nextArrowColor);
        _nextArrow.style.position = Position.Absolute;
        _nextArrow.style.left = new Length(50f, LengthUnit.Percent);
        _nextArrow.style.marginLeft = -_nextArrowSize / 2f - _nextSize * 3f;
        _nextArrow.style.top = _margin + _readoutSize * 2.8f;
        _root.Add(_nextArrow);
        _nextLabel = MakeLabel(_nextSize, new Color(_textColor.r, _textColor.g, _textColor.b, 0.6f));
        _nextLabel.style.position = Position.Absolute;
        _nextLabel.style.left = new Length(50f, LengthUnit.Percent);
        _nextLabel.style.marginLeft = -_nextSize * 2f;
        _nextLabel.style.top = _margin + _readoutSize * 2.8f + _nextArrowSize * 0.15f;
        _root.Add(_nextLabel);

        // The destination arrow: a box holding the arrow and, under it, the distance
        _arrowBox = new VisualElement { pickingMode = PickingMode.Ignore };
        _arrowBox.style.position = Position.Absolute;
        _arrowBox.style.width = _arrowSize;
        _arrowBox.style.height = _arrowSize;
        _arrow = MakeArrow(_arrowSize, _arrowColor);
        _arrowBox.Add(_arrow);
        _distanceLabel = MakeLabel(_distanceSize, _textColor);
        _distanceLabel.style.position = Position.Absolute;
        _distanceLabel.style.top = _arrowSize;
        _distanceLabel.style.left = -_arrowSize;
        _distanceLabel.style.width = _arrowSize * 3f;
        _distanceLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        _arrowBox.Add(_distanceLabel);
        _root.Add(_arrowBox);

        _messageLabel = MakeLabel(_messageSize, _textColor);
        _messageLabel.style.position = Position.Absolute;
        _messageLabel.style.left = 0f;
        _messageLabel.style.right = 0f;
        _messageLabel.style.top = new Length(30f, LengthUnit.Percent);
        _messageLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        _messageLabel.style.display = DisplayStyle.None;
        _root.Add(_messageLabel);

        // How to play: a panel in the upper middle of the view, shown at the start of the run
        _howTo = new VisualElement { pickingMode = PickingMode.Ignore };
        _howTo.style.position = Position.Absolute;
        _howTo.style.left = 0f;
        _howTo.style.right = 0f;
        _howTo.style.top = new Length(40f, LengthUnit.Percent);
        _howTo.style.alignItems = Align.Center;
        _howTo.style.display = DisplayStyle.None;
        for (int i = 0; i < _howToLines.Length; i++)
        {
            Label line = MakeLabel(i == 0 ? _messageSize / 2 : _distanceSize, i == 0 ? _arrowColor : _textColor);
            line.text = _howToLines[i];
            line.style.unityTextAlign = TextAnchor.MiddleCenter;
            line.style.whiteSpace = WhiteSpace.Normal;   // wrap inside the driver's half instead of running off it
            line.style.maxWidth = new Length(90f, LengthUnit.Percent);
            _howTo.Add(line);
        }
        _root.Add(_howTo);

        TruckController truck = _run.Truck;
        _rushView = new RushBarView(_root, _rushStyle, truck.GetComponent<RushMeter>(), truck);
        _run.OnDelivered += Delivered;
    }

    private void OnDestroy()
    {
        if (_run != null) _run.OnDelivered -= Delivered;
        _rushView?.Dispose();
    }

    // The sign: a big green message with the time won, and a green flash over the view that fades
    private void Delivered(int done, float bonus)
    {
        _signText = bonus > 0f ? string.Format(_deliveredFormat, Mathf.RoundToInt(bonus)) : _deliveredLastText;
        _signSeconds = _deliveredSeconds;
        _signUntil = Time.unscaledTime + _signSeconds;
    }

    private void Update()
    {
        TruckController truck = _run.Truck;
        int speed = Mathf.RoundToInt(Mathf.Abs(truck.ForwardSpeed) * _speedUnitFactor);
        if (speed != _shownSpeed)
        {
            _shownSpeed = speed;
            _speedLabel.text = string.Format(_speedFormat, speed);
        }

        float left = _run.TimeLeft;
        int whole = Mathf.CeilToInt(left);
        if (whole != _shownSeconds)
        {
            _shownSeconds = whole;
            _timeLabel.text = string.Format(_timeFormat, whole / 60, whole % 60);
            _counterLabel.text = string.Format(_counterFormat, _run.Delivered, _run.Total);
        }
        _timeLabel.style.color = left <= _warningSeconds ? _warningColor : _textColor;
        _rushView.Update();
        UpdateMessage();
        UpdateHowTo();
    }

    // Shown from the start of the run until the time is up or the first delivery is made
    private void UpdateHowTo()
    {
        if (_runStartedAt < 0f && _run.enabled) _runStartedAt = Time.unscaledTime;
        bool show = _runStartedAt >= 0f && _run.Delivered == 0 && _run.State == RunState.Running
            && Time.unscaledTime - _runStartedAt < _howToSeconds;
        _howTo.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void UpdateMessage()
    {
        float now = Time.unscaledTime;
        string text = null;
        Color color = _textColor;
        if (now < _signUntil)
        {
            text = _signText;
            color = _deliveredColor;
            float fade = (_signUntil - now) / _flashSeconds;
            _flash.style.backgroundColor = new Color(_deliveredColor.r, _deliveredColor.g, _deliveredColor.b, _flashAlpha * Mathf.Clamp01(fade - (_signSeconds - _flashSeconds) / _flashSeconds));
        }
        else
        {
            _flash.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
            if (_run.State == RunState.Running && _run.WaitingForPizza) { text = _noPizzaText; color = _warningColor; }
            else if (_run.State == RunState.Running && _run.TooFast) { text = _slowDownText; color = _warningColor; }
        }
        _messageLabel.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (text != null)
        {
            _messageLabel.text = text;
            _messageLabel.style.color = color;
        }
    }

    // After the chase camera has moved
    private void LateUpdate()
    {
        bool active = _run.HasCurrent && _run.State == RunState.Running;
        _arrowBox.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        bool hasNext = active && _run.HasNext;
        _nextArrow.style.display = hasNext ? DisplayStyle.Flex : DisplayStyle.None;
        _nextLabel.style.display = hasNext ? DisplayStyle.Flex : DisplayStyle.None;
        Rect view = _root.contentRect;
        if (!active || float.IsNaN(view.width) || view.width < 1f) return;

        PointAt(_run.Current, view, out Vector2 position, out float angle, out bool onScreen);
        _arrowBox.style.left = position.x - _arrowSize / 2f;
        _arrowBox.style.top = position.y - _arrowSize / 2f;
        _arrow.style.rotate = new Rotate(new Angle(angle, AngleUnit.Degree));
        int metres = Mathf.RoundToInt(_run.DistanceTo(_run.Current));
        if (metres != _shownMetres)
        {
            _shownMetres = metres;
            _distanceLabel.text = string.Format(_distanceFormat, metres);
        }

        if (!hasNext) return;
        // The preview only turns toward the next destination, seen from the screen's centre
        PointAt(_run.Next, view, out _, out float nextAngle, out _);
        _nextArrow.style.rotate = new Rotate(new Angle(nextAngle, AngleUnit.Degree));
        int nextMetres = Mathf.RoundToInt(_run.DistanceTo(_run.Next));
        if (nextMetres != _shownNextMetres)
        {
            _shownNextMetres = nextMetres;
            _nextLabel.text = string.Format(_nextFormat, nextMetres);
        }
    }

    // Where the arrow sits (px from the view's top left, its centre) and how far it is turned (degrees clockwise from up).
    // On screen: above the destination, pointing down at it. Off screen or behind: on the edge, pointing outward.
    private void PointAt(Vector2 spot, Rect view, out Vector2 position, out float angle, out bool onScreen)
    {
        Vector3 viewport = _camera.WorldToViewportPoint(new Vector3(spot.x, _aimHeight, spot.y));
        bool behind = viewport.z < 0f;
        // Behind the camera the projection is mirrored: flip it so the arrow points the way to turn
        Vector2 fromCentre = new Vector2((viewport.x - 0.5f) * (behind ? -1f : 1f) * view.width, (viewport.y - 0.5f) * (behind ? -1f : 1f) * view.height);
        float halfW = view.width / 2f - _edgeMargin, halfH = view.height / 2f - _edgeMargin;
        onScreen = !behind && Mathf.Abs(fromCentre.x) <= halfW && Mathf.Abs(fromCentre.y) <= halfH;
        if (onScreen)
        {
            position = new Vector2(view.width / 2f + fromCentre.x, view.height / 2f - fromCentre.y - _hoverOffset);
            angle = 180f;
            return;
        }
        if (fromCentre.sqrMagnitude < 0.0001f) fromCentre = Vector2.down;   // straight behind: point down
        float scale = Mathf.Min(halfW / Mathf.Max(Mathf.Abs(fromCentre.x), 0.0001f), halfH / Mathf.Max(Mathf.Abs(fromCentre.y), 0.0001f));
        Vector2 edge = fromCentre * scale;
        position = new Vector2(view.width / 2f + edge.x, view.height / 2f - edge.y);
        angle = Mathf.Atan2(fromCentre.x, fromCentre.y) * Mathf.Rad2Deg;
    }

    private static void Fill(VisualElement element)
    {
        element.style.position = Position.Absolute;
        element.style.left = element.style.right = element.style.top = element.style.bottom = 0f;
    }

    private static VisualElement MakeArrow(float size, Color color)
    {
        VisualElement arrow = new VisualElement { pickingMode = PickingMode.Ignore };
        arrow.style.width = size;
        arrow.style.height = size;
        arrow.generateVisualContent += context =>
        {
            Painter2D painter = context.painter2D;
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(size / 2f, 0f));
            painter.LineTo(new Vector2(size, size));
            painter.LineTo(new Vector2(size / 2f, size * 0.7f));
            painter.LineTo(new Vector2(0f, size));
            painter.ClosePath();
            painter.Fill();
        };
        return arrow;
    }

    private Label MakeLabel(int size, Color color)
    {
        Label label = new Label { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.color = color;
        UiTheme.HudText(label);
        return label;
    }
}
