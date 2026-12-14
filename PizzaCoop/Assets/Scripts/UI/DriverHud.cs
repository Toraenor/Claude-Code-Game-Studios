using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The driver's HUD: speed, time left, and a progress bar along the route with the ramps marked.
/// Implements story-002 (design/game-brief.md, MVP feature 4). Built in code with UI Toolkit from
/// the values below; it only reads the run, never changes it.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class DriverHud : MonoBehaviour
{
    [Tooltip("Scene link: the run to show.")]
    [SerializeField] private RouteRun _run;

    [Header("Text")]
    [SerializeField] private string _speedFormat = "{0} km/h";
    [SerializeField] private string _timeFormat = "{0}:{1:00}";
    [SerializeField] private string _finishText = "FINISH!";
    [SerializeField] private string _timeUpText = "TIME'S UP";
    [SerializeField] private int _readoutSize = 36;
    [SerializeField] private int _messageSize = 72;
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _warningColor = new Color(1f, 0.35f, 0.25f);
    [Tooltip("Time left (s) at or below which the clock turns to the warning colour.")]
    [SerializeField] private float _warningSeconds = 30f;

    [Header("Progress bar")]
    [SerializeField] private float _barWidth = 640f;
    [SerializeField] private float _barHeight = 18f;
    [SerializeField] private float _barBottom = 28f;
    [SerializeField] private float _markerWidth = 6f;
    [SerializeField] private float _markerOverhang = 8f;
    [SerializeField] private Color _barBackColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color _barFillColor = new Color(0.98f, 0.78f, 0.2f);
    [SerializeField] private Color _rampMarkerColor = new Color(0.4f, 0.85f, 1f);

    [Header("Rush meter (story 009)")]
    [SerializeField] private RushBarStyle _rushStyle = new RushBarStyle();

    [Header("Layout")]
    [SerializeField] private float _margin = 24f;
    [Tooltip("Metres per second to km/h.")]
    [SerializeField] private float _speedUnitFactor = 3.6f;

    private Label _speedLabel;
    private Label _timeLabel;
    // Last values written to the labels: a label's text is rebuilt only when its number changes
    private int _shownSpeed = int.MinValue;
    private int _shownSeconds = int.MinValue;
    private Label _messageLabel;
    private VisualElement _messageFace, _messageBox, _timeChip;
    private VisualElement _fill;
    private RushMeter _rush;
    private TruckController _truck;
    private RushBarView _rushView;

    private void Awake()
    {
        if (_run == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("DriverHud: the run or the panel settings are not assigned. Use the DriverHud prefab (Assets/Prefabs/DriverHud.prefab) and link its run in the scene.", this);
            enabled = false;
        }
    }

    // Start, not OnEnable: the route lists its ramps in its own Awake
    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        float sc = UiTheme.Scale;
        // Speed chip (top left) and clock chip (top right): cream paper, ink border, hard shadow
        VisualElement speedFace = UiTheme.MakePanel(root, out VisualElement speedHolder, -1f, 24f, 6f);
        speedHolder.style.position = Position.Absolute; speedHolder.style.left = _margin; speedHolder.style.top = _margin;
        speedFace.style.flexDirection = FlexDirection.Row; speedFace.style.alignItems = Align.FlexEnd;
        speedFace.style.paddingTop = speedFace.style.paddingBottom = 6f * sc;
        _speedLabel = UiTheme.Text(speedFace, "0", 70, UiTheme.Ink, true, TextAnchor.LowerCenter);
        UiTheme.Text(speedFace, "KM/H", 22, UiTheme.AccentDark, true, TextAnchor.LowerLeft).style.marginLeft = 8f * sc;

        VisualElement timeFace = UiTheme.MakePanel(root, out VisualElement timeHolder, -1f, 24f, 6f);
        timeHolder.style.position = Position.Absolute; timeHolder.style.right = _margin; timeHolder.style.top = _margin;
        timeFace.style.paddingTop = timeFace.style.paddingBottom = 6f * sc;
        _timeLabel = UiTheme.Text(timeFace, "0:00", 70, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _timeChip = timeFace;

        VisualElement msgFace = UiTheme.MakePanel(root, out VisualElement msgHolder, -1f, 30f, 8f);
        msgHolder.style.position = Position.Absolute; msgHolder.style.left = 0f; msgHolder.style.right = 0f;
        msgHolder.style.top = new Length(35f, LengthUnit.Percent);
        msgHolder.style.alignItems = Align.Center;
        msgHolder.style.backgroundColor = Color.clear;
        msgHolder.Q("shadow").style.display = DisplayStyle.None;
        msgFace.style.alignSelf = Align.Center;
        msgFace.style.paddingLeft = msgFace.style.paddingRight = 34f * sc;
        _messageLabel = UiTheme.Text(msgFace, "", 72, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _messageFace = msgFace;
        _messageBox = msgHolder;
        _messageBox.style.display = DisplayStyle.None;

        // Progress bar: an inked tube, filled in butter yellow, ramps marked with blue notches
        VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.position = Position.Absolute;
        bar.style.bottom = _barBottom;
        bar.style.left = new Length(50f, LengthUnit.Percent);
        bar.style.marginLeft = -_barWidth / 2f;
        bar.style.width = _barWidth;
        bar.style.height = _barHeight;
        bar.style.backgroundColor = UiTheme.Panel;
        UiTheme.Border(bar, 3f, UiTheme.Ink);
        UiTheme.Radius(bar, 14f);
        root.Add(bar);

        _fill = new VisualElement { pickingMode = PickingMode.Ignore };
        _fill.style.height = Length.Percent(100f);
        _fill.style.backgroundColor = UiTheme.Success;
        UiTheme.Radius(_fill, 11f);
        bar.Add(_fill);

        _truck = _run.Route.Truck;
        _rush = _truck.GetComponent<RushMeter>();
        _rushView = new RushBarView(root, _rushStyle, _rush, _truck);

        float length = _run.Route.Tuning.routeLength;
        foreach (float rampStart in _run.Route.RampStarts)
        {
            VisualElement marker = new VisualElement { pickingMode = PickingMode.Ignore };
            marker.style.position = Position.Absolute;
            marker.style.left = rampStart / length * _barWidth - _markerWidth / 2f;
            marker.style.top = -_markerOverhang;
            marker.style.width = _markerWidth;
            marker.style.height = _barHeight + _markerOverhang * 2f;
            marker.style.backgroundColor = UiTheme.Nav;
            UiTheme.Border(marker, 2f, UiTheme.Ink);
            bar.Add(marker);
        }
    }

    private void OnDestroy() => _rushView?.Dispose();

    private void Update()
    {
        TruckController truck = _run.Route.Truck;
        int speed = Mathf.RoundToInt(Mathf.Abs(truck.ForwardSpeed) * _speedUnitFactor);
        if (speed != _shownSpeed)
        {
            _shownSpeed = speed;
            _speedLabel.text = speed.ToString();
        }

        float left = _run.TimeLeft;
        int whole = Mathf.CeilToInt(left);
        if (whole != _shownSeconds)
        {
            _shownSeconds = whole;
            _timeLabel.text = string.Format(_timeFormat, whole / 60, whole % 60);
        }
        bool urgent = left <= _warningSeconds && _run.State == RunState.Running;
        _timeChip.style.backgroundColor = urgent ? UiTheme.Accent : UiTheme.Panel;
        _timeLabel.style.color = urgent ? UiTheme.TextInverse : UiTheme.Ink;

        _fill.style.width = Length.Percent(Mathf.Clamp01(_run.Route.Progress) * 100f);

        _rushView.Update();

        if (_run.State == RunState.Running) _messageBox.style.display = DisplayStyle.None;
        else
        {
            bool finished = _run.State == RunState.Finished;
            _messageBox.style.display = DisplayStyle.Flex;
            _messageLabel.text = finished ? _finishText : _timeUpText;
            _messageFace.style.backgroundColor = finished ? UiTheme.Success : UiTheme.Accent;
            _messageLabel.style.color = finished ? UiTheme.Ink : UiTheme.TextInverse;
        }
    }

    private Label MakeLabel(int size)
    {
        Label label = new Label { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.color = _textColor;
        UiTheme.HudText(label);
        return label;
    }
}
