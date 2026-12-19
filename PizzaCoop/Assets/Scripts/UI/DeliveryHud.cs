using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The driver's HUD in the city (stories 008 and 018, design/game-brief.md MVP feature 4), in the alpha paper style
/// (design/art/alpha-ui-style.md): a speed chip with a speed bar, a clock chip that turns red and pulses when time is short,
/// a score chip (the points, the stars with the points each needs, a "+85" / "-30" pop for each delivery or lost order),
/// one inked arrow per waiting customer in their colour (at the screen edge when the stop is off screen or behind) with
/// their letter and distance on a paper pill, bright when their pizza is in the rack and faded otherwise, banners for
/// "delivered" / "order lost" / "slow down" / "no pizza" / "not their pizza", the how-to card, and the Rush bar.
/// Story 034: an arrow in the gang's colour with the word RIVAL for each rival van, a "!" on the pill of the customer a
/// thief is after, banners when a van sets off and when an order is stolen, and "COLD" on the points of a cold pizza.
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
    [Tooltip("{0} = the customer's letter, {1} = metres to their stop.")]
    [SerializeField] private string _distanceFormat = "{0}  {1} m";
    [SerializeField] private string _scoreTitle = "SCORE";
    [Tooltip("{0} = points a delivery earned.")]
    [SerializeField] private string _gainFormat = "+{0}";
    [Tooltip("{0} = points a lost order cost.")]
    [SerializeField] private string _lossFormat = "-{0}";
    [SerializeField] private string _deliveredText = "DELIVERED!";
    [SerializeField] private string _lostText = "ORDER LOST!";
    [SerializeField] private string _noPizzaText = "NO PIZZA IN THE RACK!";
    [SerializeField] private string _notTheirsText = "NOT THEIR PIZZA!";
    [SerializeField] private string _slowDownText = "SLOW DOWN!";
    [Tooltip("{0} = points a cold pizza earned (story 034).")]
    [SerializeField] private string _coldGainFormat = "+{0} COLD";
    [SerializeField] private string _stolenText = "ORDER STOLEN!";
    [Tooltip("{0} = the letter of the customer a rival thief is after.")]
    [SerializeField] private string _thiefText = "RIVAL AFTER {0}!";
    [SerializeField] private string _rammerText = "RIVALS! DON'T PARK!";
    [Tooltip("The pill of a rival van. {0} = metres to it.")]
    [SerializeField] private string _rivalFormat = "RIVAL  {0} m";
    [Tooltip("The pill of the customer a rival thief is after. {0} = their letter, {1} = metres to their stop.")]
    [SerializeField] private string _targetFormat = "{0}!  {1} m";

    [Header("Colours")]
    [Tooltip("Opacity of the arrow of a customer whose pizza is not in the rack.")]
    [Range(0f, 1f)] [SerializeField] private float _notReadyAlpha = 0.4f;
    [Tooltip("Time left (s) at or below which the clock chip turns red and pulses.")]
    [SerializeField] private float _warningSeconds = 20f;

    [Header("Arrow")]
    [SerializeField] private float _arrowSize = 64f;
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
        "SERVE THE CUSTOMERS BEFORE THEY GIVE UP",
        "Follow the arrows to the beacons",
        "A bright arrow: their pizza is in the rack",
        "Slow down inside the circle to hand it over",
    };
    [Tooltip("Seconds the how-to lines stay after the run starts (they go early at the first delivery).")]
    [SerializeField] private float _howToSeconds = 9f;

    [Header("Signs")]
    [Tooltip("Seconds the delivered / order lost message and the flash stay.")]
    [SerializeField] private float _deliveredSeconds = 1.6f;
    [SerializeField] private float _flashSeconds = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float _flashAlpha = 0.35f;
    [Tooltip("How long a star that was just earned bounces in the score chip (s), and how big it gets.")]
    [SerializeField] private float _starSeconds = 0.9f;
    [SerializeField] private float _starPop = 1.7f;
    [Tooltip("How long the '+85' / '-30' of a delivery or a lost order floats up beside the score (s).")]
    [SerializeField] private float _pointsPopSeconds = 1.4f;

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
    private Label _scoreValue;
    private Label _pointsPop;
    private float _pointsPopAt = float.NegativeInfinity;
    private VisualElement[] _starSlots;
    private VisualElement _starRow;
    private VisualElement _bannerHolder, _bannerFace;
    private Label _bannerLabel;
    private VisualElement _howTo;
    private float _runStartedAt = -1f;

    // One per waiting customer: the arrow, and their letter and distance on a pill under it
    private class Pointer
    {
        public VisualElement Box, Arrow;
        public Label Distance;
        public int Metres = int.MinValue;
        public int Ready = -1;   // 1 ready, 0 not, -1 not shown yet
        public bool Targeted;
    }

    private Pointer[] _pointers;
    private Pointer _thiefPointer, _rammerPointer;
    private VisualElement _flash;
    private RushBarView _rushView;
    private int _shownSpeed = int.MinValue;
    private int _shownSeconds = int.MinValue;
    private int _shownScore = -1;
    private int _shownStars = -1;
    private string _shownBanner;
    private float _signUntil = -1f;
    private float _signSeconds;
    private string _signText;
    private bool _signGood;
    private float _starAt = float.NegativeInfinity;
    private int _starPopped;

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
        BuildScoreChip(column);

        // One arrow per waiting customer, in their colour: a box holding the arrow and, under it, their letter and distance on a paper pill
        // In a layer of their own under the banners, so a ready arrow brought to the front never covers a banner
        VisualElement arrowLayer = new VisualElement { pickingMode = PickingMode.Ignore };
        Fill(arrowLayer);
        _root.Add(arrowLayer);
        _pointers = new Pointer[_run.CustomerCount];
        for (int slot = 0; slot < _pointers.Length; slot++) _pointers[slot] = MakePointer(arrowLayer, _run.Tuning.ColorOf(slot));
        // The rival vans' arrows (story 034), in the gang's colour, in a layer over the customers' ones (and under the banners)
        VisualElement rivalLayer = new VisualElement { pickingMode = PickingMode.Ignore };
        Fill(rivalLayer);
        _root.Add(rivalLayer);
        _thiefPointer = MakePointer(rivalLayer, _run.Tuning.rivalColor);
        _rammerPointer = MakePointer(rivalLayer, _run.Tuning.rivalColor);

        // Banner: one paper strip for "delivered" / "order lost" / "slow down" / "no pizza" / "not their pizza"
        _bannerHolder = new VisualElement { pickingMode = PickingMode.Ignore };
        _bannerHolder.style.position = Position.Absolute;
        _bannerHolder.style.left = 0f; _bannerHolder.style.right = 0f;
        // Right under the score chip, whatever the screen's shape, so it never covers the clock or the stars
        column.RegisterCallback<GeometryChangedEvent>(_ => _bannerHolder.style.top = column.layout.yMax + 10f * S);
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
            Label line = UiTheme.Text(howFace, _howToLines[i], i == 0 ? 36 : 26, i == 0 ? UiTheme.Accent : UiTheme.Ink, i == 0, TextAnchor.MiddleCenter);
            line.style.marginBottom = i == 0 ? 8f * S : 2f * S;
        }
        _root.Add(_howTo);

        TruckController truck = _run.Truck;
        _rushView = new RushBarView(_root, _rushStyle, truck.GetComponent<RushMeter>(), truck);
        _run.OnDelivered += Delivered;
        _run.OnOrderLost += OrderLost;
        _run.OnStarEarned += StarEarned;
        _run.OnThiefSent += ThiefSent;
        _run.OnRammerSent += RammerSent;
    }

    // An arrow in this colour, and under it a paper pill with a border in the same colour for the letter and the distance
    private Pointer MakePointer(VisualElement layer, Color color)
    {
        Pointer pointer = new Pointer { Box = new VisualElement { pickingMode = PickingMode.Ignore } };
        pointer.Box.style.position = Position.Absolute;
        pointer.Box.style.width = _arrowSize;
        pointer.Box.style.height = _arrowSize;
        pointer.Arrow = MakeArrow(_arrowSize, color);
        pointer.Box.Add(pointer.Arrow);
        VisualElement pillBox = new VisualElement { pickingMode = PickingMode.Ignore };
        pillBox.style.position = Position.Absolute; pillBox.style.left = -_arrowSize; pillBox.style.width = _arrowSize * 3f;
        pillBox.style.top = _arrowSize * 1.02f; pillBox.style.alignItems = Align.Center;
        VisualElement pillFace = UiTheme.MakePanel(pillBox, out _, -1f, 18f, 4f);
        pillFace.style.paddingTop = pillFace.style.paddingBottom = 2f * S;
        pillFace.style.paddingLeft = pillFace.style.paddingRight = 14f * S;
        pillFace.style.borderLeftColor = pillFace.style.borderRightColor = pillFace.style.borderTopColor = pillFace.style.borderBottomColor = color;
        pointer.Distance = UiTheme.Text(pillFace, "", 34, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        pointer.Distance.style.whiteSpace = WhiteSpace.NoWrap;
        pointer.Box.Add(pillBox);
        layer.Add(pointer.Box);
        return pointer;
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

    // Right, under the clock: the points, a "+85" / "-30" that floats up beside them, and one star per target with the points it needs
    private void BuildScoreChip(VisualElement parent)
    {
        VisualElement face = UiTheme.MakePanel(parent, out VisualElement holder, -1f, 22f, 5f);
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 8f * S; face.style.paddingBottom = 8f * S;
        face.style.paddingLeft = face.style.paddingRight = 18f * S;
        VisualElement count = new VisualElement { pickingMode = PickingMode.Ignore };
        count.style.flexDirection = FlexDirection.Row; count.style.alignItems = Align.Center;
        UiTheme.Text(count, _scoreTitle, 20, UiTheme.AccentDark, true, TextAnchor.MiddleCenter).style.marginRight = 8f * S;
        _scoreValue = UiTheme.Text(count, "0", 56, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _scoreValue.style.whiteSpace = WhiteSpace.NoWrap;
        face.Add(count);
        // The pop sits left of the chip, over the road's sky, so it hides nothing the driver needs
        _pointsPop = UiTheme.Text(holder, "", 44, UiTheme.Ink, true, TextAnchor.MiddleRight);
        _pointsPop.style.position = Position.Absolute;
        _pointsPop.style.right = new Length(100f, LengthUnit.Percent);
        _pointsPop.style.top = 6f * S;
        _pointsPop.style.marginRight = 10f * S;
        _pointsPop.style.whiteSpace = WhiteSpace.NoWrap;
        _pointsPop.style.display = DisplayStyle.None;
        _starRow = new VisualElement { pickingMode = PickingMode.Ignore };
        _starRow.style.flexDirection = FlexDirection.Row;
        _starRow.style.marginTop = 2f * S;
        _starSlots = new VisualElement[_run.Tuning.starPoints.Length];
        for (int i = 0; i < _starSlots.Length; i++)
        {
            VisualElement column = new VisualElement { pickingMode = PickingMode.Ignore };
            column.style.alignItems = Align.Center;
            column.style.marginLeft = column.style.marginRight = 6f * S;
            _starSlots[i] = new VisualElement { pickingMode = PickingMode.Ignore };
            column.Add(_starSlots[i]);
            UiTheme.Text(column, _run.Tuning.starPoints[i].ToString(), 24, UiTheme.Ink, true, TextAnchor.MiddleCenter);
            _starRow.Add(column);
        }
        face.Add(_starRow);
    }

    private void ShowStars(int stars)
    {
        for (int i = 0; i < _starSlots.Length; i++)
        {
            _starSlots[i].Clear();
            UiParts.Star(_starSlots[i], 44f, i < stars);
        }
    }

    // The "+85" or "-30" rises and fades beside the score
    private void PopPoints(string text, Color color)
    {
        _pointsPop.text = text;
        _pointsPop.style.color = color;
        _pointsPopAt = Time.unscaledTime;
    }

    private void UpdatePointsPop()
    {
        float t = (Time.unscaledTime - _pointsPopAt) / _pointsPopSeconds;
        _pointsPop.style.display = t >= 0f && t < 1f ? DisplayStyle.Flex : DisplayStyle.None;
        if (t < 0f || t >= 1f) return;
        float rise = GameSettings.ReduceEffects ? 0f : -30f * S * t;
        _pointsPop.style.translate = new Translate(0f, rise);
        _pointsPop.style.opacity = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
    }

    private void StarEarned(int stars)
    {
        _starAt = Time.unscaledTime;
        _starPopped = stars - 1;
    }

    // The star just earned swells and settles in its place in the chip, so it covers nothing on the road (not with reduced effects)
    private void UpdateStarPop()
    {
        float t = (Time.unscaledTime - _starAt) / _starSeconds;
        float scale = t >= 1f || GameSettings.ReduceEffects ? 1f : Mathf.Lerp(1f, _starPop, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
        _starSlots[_starPopped].style.scale = new Scale(new Vector3(scale, scale, 1f));
    }

    private void OnDestroy()
    {
        if (_run != null)
        {
            _run.OnDelivered -= Delivered;
            _run.OnOrderLost -= OrderLost;
            _run.OnStarEarned -= StarEarned;
            _run.OnThiefSent -= ThiefSent;
            _run.OnRammerSent -= RammerSent;
        }
        _rushView?.Dispose();
    }

    // The sign: a banner, and for a delivery a flash over the view that fades
    private void Delivered(int slot, int points)
    {
        ShowSign(_deliveredText, true);
        PopPoints(string.Format(_run.LastDeliveryCold > _run.Tuning.coldShownAbove ? _coldGainFormat : _gainFormat, points), UiTheme.Ink);
    }

    private void OrderLost(int slot, int points)
    {
        ShowSign(_run.LastLossStolen ? _stolenText : _lostText, false);
        if (points > 0) PopPoints(string.Format(_lossFormat, points), UiTheme.Danger);
    }

    private void ThiefSent(int slot) => ShowSign(string.Format(_thiefText, _run.Tuning.LetterOf(slot)), false);

    private void RammerSent() => ShowSign(_rammerText, false);

    private void ShowSign(string text, bool good)
    {
        _signText = text;
        _signGood = good;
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
        if (_run.Score != _shownScore)
        {
            _shownScore = _run.Score;
            _scoreValue.text = _run.Score.ToString();
        }
        if (_run.Stars != _shownStars)
        {
            _shownStars = _run.Stars;
            ShowStars(_run.Stars);
        }
        UpdateStarPop();
        UpdatePointsPop();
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
        _flash.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
        if (now < _signUntil)
        {
            text = _signText;
            fill = _signGood ? UiTheme.Success : UiTheme.Accent;
            if (!_signGood) ink = UiTheme.TextInverse;
            float fade = (_signUntil - now) / _flashSeconds;
            if (_signGood)
                _flash.style.backgroundColor = new Color(_deliveredColorValue.r, _deliveredColorValue.g, _deliveredColorValue.b, _flashAlpha * Mathf.Clamp01(fade - (_signSeconds - _flashSeconds) / _flashSeconds));
        }
        else if (_run.State == RunState.Running && (_run.WaitingForPizza || _run.WrongPizza || _run.TooFast))
        {
            text = _run.TooFast ? _slowDownText : _run.WrongPizza ? _notTheirsText : _noPizzaText;
            fill = UiTheme.Accent; ink = UiTheme.TextInverse;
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
        bool active = _run.HasDestinations && _run.State == RunState.Running;
        Rect view = _root.contentRect;
        bool laidOut = !float.IsNaN(view.width) && view.width >= 1f;
        for (int slot = 0; slot < _pointers.Length; slot++)
        {
            Pointer pointer = _pointers[slot];
            pointer.Box.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (!active || !laidOut) continue;
            Vector2 spot = _run.SpotOf(slot);
            PointAt(spot, view, out Vector2 position, out float angle, out _);
            pointer.Box.style.left = position.x - _arrowSize / 2f;
            pointer.Box.style.top = position.y - _arrowSize / 2f;
            pointer.Arrow.style.rotate = new Rotate(new Angle(angle, AngleUnit.Degree));
            int metres = Mathf.RoundToInt(_run.DistanceTo(spot));
            bool targeted = _run.ThiefTarget == slot;
            if (metres != pointer.Metres || targeted != pointer.Targeted)
            {
                pointer.Metres = metres;
                pointer.Targeted = targeted;
                pointer.Distance.text = string.Format(targeted ? _targetFormat : _distanceFormat, _run.Tuning.LetterOf(slot), metres);
            }
            // Bright and on top when the customer's pizza is in the rack, faded behind the others when it is not
            bool ready = _run.IsReady(slot);
            if ((ready ? 1 : 0) != pointer.Ready)
            {
                pointer.Ready = ready ? 1 : 0;
                pointer.Box.style.opacity = ready ? 1f : _notReadyAlpha;
                if (ready) pointer.Box.BringToFront();
            }
        }
        RivalPointer(_thiefPointer, active && laidOut ? _run.Gang?.Thief : null, view);
        RivalPointer(_rammerPointer, active && laidOut ? _run.Gang?.Rammer : null, view);
    }

    // A rival van's arrow: shown while it is on its way, at the van
    private void RivalPointer(Pointer pointer, TrafficCar van, Rect view)
    {
        pointer.Box.style.display = van != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (van == null) return;
        PointAt(van.WorldPosition, view, out Vector2 position, out float angle, out _);
        pointer.Box.style.left = position.x - _arrowSize / 2f;
        pointer.Box.style.top = position.y - _arrowSize / 2f;
        pointer.Arrow.style.rotate = new Rotate(new Angle(angle, AngleUnit.Degree));
        int metres = Mathf.RoundToInt(_run.DistanceTo(van.WorldPosition));
        if (metres != pointer.Metres)
        {
            pointer.Metres = metres;
            pointer.Distance.text = string.Format(_rivalFormat, metres);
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
