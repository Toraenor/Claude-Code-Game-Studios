using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The driver's HUD in the city (story-008, design/game-brief.md MVP feature 4), in the alpha paper style
/// (design/art/alpha-ui-style.md): a speed chip with a speed bar, a clock chip that turns red and pulses when time is short,
/// a deliveries chip (one pip per order, the next destination's distance under it), an inked arrow to the active destination
/// (at the screen edge when it is off screen or behind) with its distance on a paper pill, banners for "delivered" /
/// "slow down" / "no pizza", the how-to card, and the Rush bar.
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
    [SerializeField] private string _timeFormat = "{0}:{1:00}";
    [SerializeField] private string _distanceFormat = "{0} m";
    [SerializeField] private string _nextFormat = "NEXT {0} m";
    [Tooltip("{0} = seconds added for the next trip.")]
    [SerializeField] private string _deliveredFormat = "DELIVERED!  +{0}s";
    [SerializeField] private string _deliveredLastText = "ALL DELIVERED!";
    [SerializeField] private string _noPizzaText = "NO PIZZA IN THE RACK!";
    [SerializeField] private string _slowDownText = "SLOW DOWN!";

    [Header("Colours")]
    [SerializeField] private Color _arrowColor = new Color(1f, 0.85f, 0.15f);
    [Tooltip("Time left (s) at or below which the clock chip turns red and pulses.")]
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
    private Label _speedValue;
    private VisualElement _speedFill;
    private VisualElement _timeHolder, _timeFace;
    private Label _timeValue;
    private VisualElement[] _pips = new VisualElement[0];
    private VisualElement _pipRow;
    private Label _nextLabel;
    private VisualElement _nextArrow;
    private VisualElement _nextRow;
    private VisualElement _bannerHolder, _bannerFace;
    private Label _bannerLabel;
    private VisualElement _howTo;
    private float _runStartedAt = -1f;
    private VisualElement _arrowBox;
    private VisualElement _arrow;
    private Label _distanceLabel;
    private VisualElement _flash;
    private RushBarView _rushView;
    private int _shownSpeed = int.MinValue;
    private int _shownSeconds = int.MinValue;
    private int _shownMetres = int.MinValue;
    private int _shownNextMetres = int.MinValue;
    private int _shownDelivered = -1;
    private string _shownBanner;
    private float _signUntil = -1f;
    private float _signSeconds;
    private string _signText = "";

    private static float S => UiTheme.Scale;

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
        _flash.style.backgroundColor = new Color(_deliveredColorValue.r, _deliveredColorValue.g, _deliveredColorValue.b, 0f);
        _root.Add(_flash);

        BuildSpeedChip();
        VisualElement column = new VisualElement { pickingMode = PickingMode.Ignore };   // the clock with the deliveries under it
        column.style.position = Position.Absolute; column.style.right = _margin; column.style.top = _margin;
        column.style.alignItems = Align.FlexEnd;
        _root.Add(column);
        BuildTimeChip(column);
        BuildDeliveriesChip(column);

        // The destination arrow: a box holding the arrow and, under it, the distance on a paper pill
        _arrowBox = new VisualElement { pickingMode = PickingMode.Ignore };
        _arrowBox.style.position = Position.Absolute;
        _arrowBox.style.width = _arrowSize;
        _arrowBox.style.height = _arrowSize;
        _arrow = MakeArrow(_arrowSize, _arrowColor);
        _arrowBox.Add(_arrow);
        VisualElement pillBox = new VisualElement { pickingMode = PickingMode.Ignore };
        pillBox.style.position = Position.Absolute; pillBox.style.left = -_arrowSize; pillBox.style.width = _arrowSize * 3f;
        pillBox.style.top = _arrowSize * 1.02f; pillBox.style.alignItems = Align.Center;
        VisualElement pillFace2 = UiTheme.MakePanel(pillBox, out VisualElement pillHolder, -1f, 18f, 4f);
        pillFace2.style.paddingTop = pillFace2.style.paddingBottom = 2f * S;
        pillFace2.style.paddingLeft = pillFace2.style.paddingRight = 14f * S;
        _distanceLabel = UiTheme.Text(pillFace2, "", 34, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _arrowBox.Add(pillBox);
        _root.Add(_arrowBox);

        // Banner: one paper strip for "delivered" / "slow down" / "no pizza"
        _bannerHolder = new VisualElement { pickingMode = PickingMode.Ignore };
        _bannerHolder.style.position = Position.Absolute;
        _bannerHolder.style.left = 0f; _bannerHolder.style.right = 0f;
        _bannerHolder.style.top = new Length(26f, LengthUnit.Percent);
        _bannerHolder.style.alignItems = Align.Center;
        _bannerHolder.style.display = DisplayStyle.None;
        _bannerFace = UiTheme.MakePanel(_bannerHolder, out VisualElement bannerBox, -1f, 30f, 8f);
        bannerBox.style.maxWidth = new Length(92f, LengthUnit.Percent);
        _bannerFace.style.paddingLeft = _bannerFace.style.paddingRight = 34f * S;
        _bannerFace.style.paddingTop = _bannerFace.style.paddingBottom = 12f * S;
        _bannerLabel = UiTheme.Text(_bannerFace, "", 60, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _root.Add(_bannerHolder);

        // How to play: a paper card in the upper middle of the view, shown at the start of the run
        _howTo = new VisualElement { pickingMode = PickingMode.Ignore };
        _howTo.style.position = Position.Absolute;
        _howTo.style.left = 0f; _howTo.style.right = 0f;
        _howTo.style.top = new Length(44f, LengthUnit.Percent);
        _howTo.style.alignItems = Align.Center;
        _howTo.style.display = DisplayStyle.None;
        VisualElement howFace = UiTheme.MakePanel(_howTo, out VisualElement howBox, -1f, 26f, 7f);
        howBox.style.maxWidth = new Length(86f, LengthUnit.Percent);
        howFace.style.alignItems = Align.Center;
        for (int i = 0; i < _howToLines.Length; i++)
        {
            Label line = UiTheme.Text(howFace, _howToLines[i], i == 0 ? 38 : 26, i == 0 ? UiTheme.Accent : UiTheme.Ink, i == 0, TextAnchor.MiddleCenter);
            line.style.marginBottom = i == 0 ? 8f * S : 2f * S;
        }
        _root.Add(_howTo);

        TruckController truck = _run.Truck;
        _rushView = new RushBarView(_root, _rushStyle, truck.GetComponent<RushMeter>(), truck);
        _run.OnDelivered += Delivered;
    }

    private static readonly Color _deliveredColorValue = new Color(0.45f, 1f, 0.55f);

    // Top left: the speed in big numerals over a thin speed bar
    private void BuildSpeedChip()
    {
        VisualElement face = UiTheme.MakePanel(_root, out VisualElement holder, 214f, 24f, 6f);   // wide enough for three digits
        holder.style.position = Position.Absolute; holder.style.left = _margin; holder.style.top = _margin;
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 4f * S; face.style.paddingBottom = 10f * S;
        face.style.paddingLeft = face.style.paddingRight = 16f * S;
        _speedValue = UiTheme.Text(face, "0", 76, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _speedValue.style.whiteSpace = WhiteSpace.NoWrap;
        UiTheme.Text(face, "KM/H", 22, UiTheme.AccentDark, true, TextAnchor.MiddleCenter);
        VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.style.alignSelf = Align.Stretch;
        track.style.height = 14f * S; track.style.marginTop = 4f * S;
        track.style.backgroundColor = UiTheme.PanelAlt;
        UiTheme.Border(track, 3f, UiTheme.Ink); UiTheme.Radius(track, 10f);
        _speedFill = new VisualElement { pickingMode = PickingMode.Ignore };
        _speedFill.style.height = Length.Percent(100f);
        _speedFill.style.backgroundColor = UiTheme.Accent;
        UiTheme.Radius(_speedFill, 8f);
        track.Add(_speedFill);
        face.Add(track);
    }

    // Top right: a clock drawn in ink next to the time; the chip turns red and pulses when time is short
    private void BuildTimeChip(VisualElement parent)
    {
        _timeFace = UiTheme.MakePanel(parent, out _timeHolder, -1f, 24f, 6f);
        _timeHolder.style.marginBottom = 14f * S;
        _timeFace.style.flexDirection = FlexDirection.Row;
        _timeFace.style.alignItems = Align.Center;
        _timeFace.style.paddingTop = _timeFace.style.paddingBottom = 8f * S;
        _timeFace.style.paddingLeft = 16f * S; _timeFace.style.paddingRight = 22f * S;
        VisualElement clock = new VisualElement { pickingMode = PickingMode.Ignore };
        float cs = 58f * S;
        clock.style.width = cs; clock.style.height = cs; clock.style.marginRight = 12f * S;
        clock.generateVisualContent += ctx =>
        {
            Painter2D p = ctx.painter2D;
            Vector2 c = new Vector2(cs / 2f, cs / 2f);
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            p.BeginPath(); p.Arc(c, cs * 0.44f, 0f, 360f); p.ClosePath();
            p.fillColor = UiTheme.Hex("FFF6DE"); p.Fill();
            p.lineWidth = Mathf.Max(2.5f, cs * 0.08f); p.strokeColor = UiTheme.Ink; p.Stroke();
            p.BeginPath(); p.MoveTo(c); p.LineTo(c + new Vector2(0f, -cs * 0.27f));
            p.lineWidth = cs * 0.075f; p.Stroke();
            p.BeginPath(); p.MoveTo(c); p.LineTo(c + new Vector2(cs * 0.19f, cs * 0.06f));
            p.Stroke();
        };
        _timeFace.Add(clock);
        _timeValue = UiTheme.Text(_timeFace, "0:00", 70, UiTheme.Ink, true, TextAnchor.MiddleCenter);
    }

    // Right, under the clock: one pip per order (filled when delivered), and under it the next destination's distance
    private void BuildDeliveriesChip(VisualElement parent)
    {
        VisualElement face = UiTheme.MakePanel(parent, out VisualElement holder, -1f, 22f, 5f);
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 8f * S; face.style.paddingBottom = 8f * S;
        face.style.paddingLeft = face.style.paddingRight = 18f * S;
        UiTheme.Text(face, "DELIVERED", 20, UiTheme.AccentDark, true, TextAnchor.MiddleCenter);
        _pipRow = new VisualElement { pickingMode = PickingMode.Ignore };
        _pipRow.style.flexDirection = FlexDirection.Row;
        _pipRow.style.marginTop = 2f * S;
        face.Add(_pipRow);
        _nextRow = new VisualElement { pickingMode = PickingMode.Ignore };
        _nextRow.style.flexDirection = FlexDirection.Row; _nextRow.style.alignItems = Align.Center; _nextRow.style.marginTop = 4f * S;
        _nextArrow = MakeArrow(_nextArrowSize * S * 1.2f, UiTheme.Nav);
        _nextArrow.style.marginRight = 8f * S;
        _nextRow.Add(_nextArrow);
        _nextLabel = UiTheme.Text(_nextRow, "", 24, UiTheme.Ink, true, TextAnchor.MiddleLeft);
        face.Add(_nextRow);
    }

    private void RebuildPips(int total, int done)
    {
        _pipRow.Clear();
        _pips = new VisualElement[total];
        for (int i = 0; i < total; i++)
        {
            bool isDone = i < done;
            bool current = i == done;
            VisualElement pip = UiParts.Circle(_pipRow, 30f * S, isDone ? UiTheme.Success : UiTheme.PanelAlt, 3f);
            pip.style.marginLeft = pip.style.marginRight = 4f * S;
            pip.style.alignItems = Align.Center; pip.style.justifyContent = Justify.Center;
            if (isDone) UiTheme.Text(pip, "\u2713", 22, UiTheme.Ink, true, TextAnchor.MiddleCenter);
            else if (current) UiTheme.Border(pip, 4f, UiTheme.Nav);   // shape and a blue ring, not colour alone
            _pips[i] = pip;
        }
    }

    private void OnDestroy()
    {
        if (_run != null) _run.OnDelivered -= Delivered;
        _rushView?.Dispose();
    }

    // The sign: a banner with the time won, and a green flash over the view that fades
    private void Delivered(int done, float bonus)
    {
        _signText = bonus > 0f ? string.Format(_deliveredFormat, Mathf.RoundToInt(bonus)) : _deliveredLastText;
        _signSeconds = _deliveredSeconds;
        _signUntil = Time.unscaledTime + _signSeconds;
    }

    private void Update()
    {
        TruckController truck = _run.Truck;
        float speedMs = Mathf.Abs(truck.ForwardSpeed);
        int speed = Mathf.RoundToInt(speedMs * _speedUnitFactor);
        if (speed != _shownSpeed)
        {
            _shownSpeed = speed;
            _speedValue.text = speed.ToString();
        }
        _speedFill.style.width = Length.Percent(Mathf.Clamp01(speedMs / Mathf.Max(1f, truck.TopSpeed)) * 100f);

        float left = _run.TimeLeft;
        int whole = Mathf.CeilToInt(left);
        if (whole != _shownSeconds)
        {
            _shownSeconds = whole;
            _timeValue.text = string.Format(_timeFormat, whole / 60, whole % 60);
        }
        if (_run.Delivered != _shownDelivered || _pips.Length != _run.Total)
        {
            _shownDelivered = _run.Delivered;
            RebuildPips(_run.Total, _run.Delivered);
        }
        bool urgent = left <= _warningSeconds && _run.State == RunState.Running;
        _timeFace.style.backgroundColor = urgent ? UiTheme.Accent : UiTheme.Panel;
        _timeValue.style.color = urgent ? UiTheme.TextInverse : UiTheme.Ink;
        float pulse = urgent && !GameSettings.ReduceEffects ? 1f + 0.05f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
        _timeHolder.style.scale = new Scale(new Vector3(pulse, pulse, 1f));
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
        Color fill = UiTheme.Panel, ink = UiTheme.Ink;
        if (now < _signUntil)
        {
            text = _signText;
            fill = UiTheme.Success;
            float fade = (_signUntil - now) / _flashSeconds;
            _flash.style.backgroundColor = new Color(_deliveredColorValue.r, _deliveredColorValue.g, _deliveredColorValue.b, _flashAlpha * Mathf.Clamp01(fade - (_signSeconds - _flashSeconds) / _flashSeconds));
        }
        else
        {
            _flash.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
            if (_run.State == RunState.Running && (_run.WaitingForPizza || _run.TooFast))
            {
                text = _run.WaitingForPizza ? _noPizzaText : _slowDownText;
                fill = UiTheme.Accent; ink = UiTheme.TextInverse;
            }
        }
        _bannerHolder.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (text == null) { _shownBanner = null; return; }
        _bannerLabel.text = text;
        _bannerFace.style.backgroundColor = fill;
        _bannerLabel.style.color = ink;
        // A short pop when a banner appears (not with reduced effects)
        if (_shownBanner != text)
        {
            _shownBanner = text;
            _bannerPopStart = now;
        }
        float t = Mathf.Clamp01((now - _bannerPopStart) / 0.18f);
        float s = GameSettings.ReduceEffects ? 1f : Mathf.Lerp(0.8f, 1f, 1f - (1f - t) * (1f - t));
        _bannerHolder.style.scale = new Scale(new Vector3(s, s, 1f));
    }

    private float _bannerPopStart;

    // After the chase camera has moved
    private void LateUpdate()
    {
        bool active = _run.HasCurrent && _run.State == RunState.Running;
        _arrowBox.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
        bool hasNext = active && _run.HasNext;
        _nextRow.style.display = hasNext ? DisplayStyle.Flex : DisplayStyle.None;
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
            float b = Mathf.Max(2.5f, size * 0.07f);
            Vector2[] kite =
            {
                new Vector2(size / 2f, b), new Vector2(size - b, size - b), new Vector2(size / 2f, size * 0.68f), new Vector2(b, size - b),
            };
            painter.lineJoin = LineJoin.Round;
            for (int pass = 0; pass < 2; pass++)   // hard ink shadow, then the arrow
            {
                Vector2 off = pass == 0 ? new Vector2(size * 0.06f, size * 0.07f) : Vector2.zero;
                painter.BeginPath();
                painter.MoveTo(kite[0] + off);
                for (int i = 1; i < kite.Length; i++) painter.LineTo(kite[i] + off);
                painter.ClosePath();
                painter.fillColor = pass == 0 ? UiTheme.Ink : color;
                painter.Fill();
                if (pass == 1) { painter.lineWidth = b; painter.strokeColor = UiTheme.Ink; painter.Stroke(); }
            }
        };
        return arrow;
    }
}
