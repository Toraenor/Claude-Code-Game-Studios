using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>How a run ended.</summary>
public enum RunOutcome
{
    /// <summary>The shift ended with at least one star; on a route, crossed the finish with every order boxed in the rack.</summary>
    Won,
    /// <summary>Crossed the finish with orders missing from the rack.</summary>
    LostOrdersMissing,
    /// <summary>The time ran out: a shift without a star, or a route's deadline.</summary>
    LostTimeUp,
}

/// <summary>
/// The end screen (design/ux/alpha-player-flow.md section 6, design/art/alpha-ui-style.md section 5): result heading with
/// an icon, the stars with the points each needs, the points and the deliveries, a Driver and a Cook column of stats, and Retry (default, same seats and devices),
/// Change Seats and Main Menu. After a shift of the tour (story 019) it names the shift, marks a new best, announces what the
/// result opened, offers Next shift (the default, when the next shift is open, same seats) and Cities (back to the city
/// select) in place of Main Menu. Buttons ignore input for the first <c>_inputGuard</c> seconds so a mashed button does not skip the
/// results. Built in code with UI Toolkit; navigation comes from <see cref="MenuInput"/>. Lives on the EndScreen prefab.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(MenuInput))]
public class EndScreen : MonoBehaviour
{
    [Tooltip("Seconds after the screen appears before its buttons work.")]
    [SerializeField] private float _inputGuard = 0.7f;
    [Tooltip("Seconds between each star popping in.")]
    [SerializeField] private float _starStep = 0.25f;
    [Tooltip("Name of the main-menu scene.")]
    [SerializeField] private string _menuScene = "MainMenu";
    [SerializeField] private string _winHeading = "DELIVERED!";
    [SerializeField] private string _timeUpHeading = "TIME'S UP!";
    [SerializeField] private string _missingHeading = "MISSING PIZZAS!";
    [SerializeField] private string _winLine = "Every pizza delivered!";
    [Tooltip("{0} = points scored in the shift.")]
    [SerializeField] private string _pointsLine = "{0} points";
    [Tooltip("Added to the line above. {0} = points the next star needs.")]
    [SerializeField] private string _nextStarText = "   -   next star at {0}";
    [SerializeField] private string _allStarsText = "   -   every star!";
    [Tooltip("{0} = pizzas delivered, {1} = orders lost.")]
    [SerializeField] private string _deliveredLine = "Pizzas delivered: {0}   -   orders lost: {1}";
    [Tooltip("{0} = pizzas boxed in the rack, {1} = pizzas ordered.")]
    [SerializeField] private string _missingLine = "Arrived with only {0} of {1} pizzas boxed";
    [SerializeField] private string _timeUpLine = "Too late! The customers gave up";
    [Tooltip("Story 019. {0} = city, {1} = the shift's number, {2} = its name.")]
    [SerializeField] private string _shiftLine = "{0}  -  Shift {1}: {2}";
    [SerializeField] private string _newBestText = "NEW BEST!";
    [Tooltip("Added to the deliveries line when no earlier result of the shift had as many.")]
    [SerializeField] private string _mostDeliveriesText = "   -   most yet!";
    [Tooltip("{0} = the shift opened.")]
    [SerializeField] private string _shiftOpenedText = "NEW SHIFT OPEN: {0}";
    [Tooltip("{0} = the city opened.")]
    [SerializeField] private string _cityOpenedText = "NEW CITY OPEN: {0}";

    private MenuInput _input;
    private UiNav _nav;
    private VisualElement _layer;
    private VisualElement _panelFace;
    private float _guardLeft;
    private bool _shown, _armed;
    private ShiftEnd _shiftEnd;

    private void Awake()
    {
        _input = GetComponent<MenuInput>();
        if (GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("EndScreen: the panel settings are not assigned. Use the EndScreen prefab (Assets/Prefabs/EndScreen.prefab).", this);
            enabled = false;
        }
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;
        _layer = UiTheme.Layer(root, UiTheme.Scrim);
        _layer.style.alignItems = Align.Center;
        _layer.style.justifyContent = Justify.Center;
        _layer.style.display = DisplayStyle.None;
    }

    /// <summary>Shows the screen for this run; <paramref name="shiftEnd"/> is what a shift of the tour saved and opened (null on other runs).</summary>
    public void Show(RunStats stats, ShiftEnd shiftEnd = null)
    {
        _shiftEnd = shiftEnd;
        bool won = stats.Outcome == RunOutcome.Won;
        _layer.Clear();
        _layer.style.backgroundColor = won ? UiTheme.Scrim : UiTheme.ScrimFail;
        _nav = new UiNav();

        VisualElement face = UiTheme.MakePanel(_layer, out VisualElement holder, shiftEnd != null ? 1100f : 1000f, 28f, 8f);
        holder.style.rotate = new Rotate(new Angle(won ? 0f : -1.5f, AngleUnit.Degree));
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 14f * UiTheme.Scale;
        _panelFace = face;

        // Heading with an icon (flag for a win, clock for a loss) so it is not colour alone
        VisualElement head = new VisualElement { pickingMode = PickingMode.Ignore };
        head.style.flexDirection = FlexDirection.Row;
        head.style.alignItems = Align.Center;
        VisualElement badge = UiParts.Circle(head, 64f * UiTheme.Scale, won ? UiTheme.Success : UiTheme.Nav, 4f);
        badge.style.marginRight = 14f * UiTheme.Scale; badge.style.alignItems = Align.Center; badge.style.justifyContent = Justify.Center;
        UiTheme.Text(badge, won ? "OK" : "!", UiTheme.BodySize, UiTheme.Ink, true, TextAnchor.MiddleCenter).style.whiteSpace = WhiteSpace.NoWrap;
        string title = won ? _winHeading : stats.Outcome == RunOutcome.LostTimeUp ? _timeUpHeading : _missingHeading;
        UiTheme.OutlinedText(head, title, UiTheme.H1Size + 8, won ? UiTheme.Accent : UiTheme.Danger, true, 3f, TextAnchor.MiddleCenter);
        face.Add(head);
        if (shiftEnd != null)
            UiTheme.Text(face, string.Format(_shiftLine, shiftEnd.City != null ? shiftEnd.City.displayName : "", shiftEnd.Number, shiftEnd.Shift.displayName),
                UiTheme.BodySize - 4, UiTheme.Ink, true, TextAnchor.MiddleCenter);

        // Stars, each over the points it needs; only a delivery shift has them
        bool shift = stats.StarPoints != null;
        if (shift)
        {
            int stars = RunStats.StarsFor(stats.Score, stats.StarPoints);
            VisualElement starRow = new VisualElement { pickingMode = PickingMode.Ignore };
            starRow.style.flexDirection = FlexDirection.Row;
            starRow.style.marginTop = 6f * UiTheme.Scale;
            for (int i = 0; i < stats.StarPoints.Count; i++)
            {
                VisualElement column = new VisualElement { pickingMode = PickingMode.Ignore };
                column.style.alignItems = Align.Center;
                column.style.marginLeft = column.style.marginRight = 8f * UiTheme.Scale;
                VisualElement star = UiParts.Star(column, 86f, i < stars);
                UiTheme.Text(column, stats.StarPoints[i].ToString(), UiTheme.BodySize, UiTheme.Ink, true, TextAnchor.MiddleCenter);
                starRow.Add(column);
                if (i < stars && !GameSettings.ReduceEffects) PopStar(star, i);
            }
            face.Add(starRow);
            VisualElement count = new VisualElement { pickingMode = PickingMode.Ignore };
            count.style.flexDirection = FlexDirection.Row;
            count.style.alignItems = Align.Center;
            UiTheme.Text(count, stars + " / " + stats.StarPoints.Count + " stars", UiTheme.SmallSize, UiTheme.Ink, true, TextAnchor.MiddleCenter);
            if (shiftEnd != null && shiftEnd.NewBest)
            {
                VisualElement best = UiParts.Pill(count, _newBestText, UiTheme.Success, UiTheme.Ink, 22);
                best.style.marginLeft = 12f * UiTheme.Scale;
                best.style.rotate = new Rotate(new Angle(-4f, AngleUnit.Degree));
            }
            face.Add(count);
            int? next = RunStats.NextStarAt(stats.Score, stats.StarPoints);
            Label points = UiTheme.Text(face, string.Format(_pointsLine, stats.Score) + (next.HasValue ? string.Format(_nextStarText, next.Value) : _allStarsText),
                UiTheme.BodySize, UiTheme.Ink, true, TextAnchor.MiddleCenter);
            points.style.marginTop = 4f * UiTheme.Scale;
        }
        string why = shift ? string.Format(_deliveredLine, stats.Delivered, stats.Lost) + (shiftEnd != null && shiftEnd.NewMostDeliveries ? _mostDeliveriesText : "") : stats.Outcome == RunOutcome.Won ? _winLine : stats.Outcome == RunOutcome.LostTimeUp ? _timeUpLine : string.Format(_missingLine, stats.Boxed, stats.Ordered);
        Label line = UiTheme.Text(face, why, UiTheme.BodySize - 2, UiTheme.Ink, false, TextAnchor.MiddleCenter);
        line.style.marginTop = 4f * UiTheme.Scale; line.style.marginBottom = 10f * UiTheme.Scale;

        // What the result opened
        if (shiftEnd != null && shiftEnd.Opened.Count > 0)
        {
            VisualElement news = new VisualElement { pickingMode = PickingMode.Ignore };
            news.style.flexDirection = FlexDirection.Row;
            news.style.justifyContent = Justify.Center;
            news.style.marginBottom = 12f * UiTheme.Scale;
            foreach (TourRules.Opened opened in shiftEnd.Opened)
            {
                string text = opened.Shift != null ? string.Format(_shiftOpenedText, opened.Shift.displayName) : string.Format(_cityOpenedText, opened.City.displayName);
                VisualElement pill = UiParts.Pill(news, text, UiTheme.Success, UiTheme.Ink, 24);
                pill.style.marginLeft = pill.style.marginRight = 6f * UiTheme.Scale;
            }
            face.Add(news);
        }

        // Stats: Driver | Cook
        VisualElement table = new VisualElement { pickingMode = PickingMode.Ignore };
        table.style.flexDirection = FlexDirection.Row;
        table.style.alignSelf = Align.Stretch;
        Column(table, "DRIVER", UiTheme.Accent, ("Crashes", stats.Crashes.ToString()), ("Top speed", Mathf.RoundToInt(stats.TopSpeedKmh) + " km/h"));
        Column(table, "COOK", UiTheme.Nav, ("Dropped", stats.Dropped.ToString()), ("Pizzas boxed", shift ? stats.Boxed.ToString() : stats.Boxed + " / " + stats.Ordered));
        table.style.marginBottom = 18f * UiTheme.Scale;
        face.Add(table);

        VisualElement buttons = new VisualElement { pickingMode = PickingMode.Ignore };
        buttons.style.flexDirection = FlexDirection.Row;
        buttons.style.justifyContent = Justify.Center;
        face.Add(buttons);
        if (shiftEnd == null)
        {
            _nav.AddButton(buttons, "RETRY", Retry, true, 260f, 70f, 26).Holder.style.marginRight = 22f * UiTheme.Scale;
            _nav.AddButton(buttons, "CHANGE SEATS", ChangeSeats, false, 340f, 70f, 26).Holder.style.marginRight = 22f * UiTheme.Scale;
            _nav.AddButton(buttons, "MAIN MENU", MainMenu, false, 300f, 70f, 26);
        }
        else
        {
            bool next = shiftEnd.Next != null;
            if (next) _nav.AddButton(buttons, "NEXT SHIFT", NextShift, true, 260f, 70f, 24).Holder.style.marginRight = 16f * UiTheme.Scale;
            _nav.AddButton(buttons, "RETRY", Retry, !next, 190f, 70f, 24).Holder.style.marginRight = 16f * UiTheme.Scale;
            _nav.AddButton(buttons, "CHANGE SEATS", ChangeSeats, false, 290f, 70f, 24).Holder.style.marginRight = 16f * UiTheme.Scale;
            _nav.AddButton(buttons, "CITIES", Cities, false, 200f, 70f, 24);
        }
        // Left/right walks the row of buttons
        foreach (UiItem item in _nav.Items) item.Adjust = dir => _nav.Move(dir);
        _nav.FocusFirst();
        _nav.SetIndex(0, false);

        _layer.style.display = DisplayStyle.Flex;
        if (!GameSettings.ReduceEffects) PopPanel(holder);
        _guardLeft = _inputGuard;
        _shown = true;
        _armed = false;
        _input.Nav = null;
        AudioDirector.Play(won ? Sfx.Win : Sfx.Fail);
    }

    private static void Column(VisualElement table, string heading, Color color, (string, string) a, (string, string) b)
    {
        VisualElement col = new VisualElement { pickingMode = PickingMode.Ignore };
        col.style.flexGrow = 1f; col.style.flexBasis = 0f;
        col.style.backgroundColor = UiTheme.PanelAlt;
        UiTheme.Border(col, 3f, UiTheme.Ink); UiTheme.Radius(col, 18f);
        col.style.marginLeft = col.style.marginRight = 8f * UiTheme.Scale;
        col.style.paddingLeft = col.style.paddingRight = 18f * UiTheme.Scale;
        col.style.paddingTop = col.style.paddingBottom = 8f * UiTheme.Scale;
        UiTheme.Text(col, heading, UiTheme.BodySize, color, true);
        foreach ((string label, string value) in new[] { a, b })
        {
            VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            Label l = UiTheme.Text(row, label, UiTheme.SmallSize, UiTheme.Ink); l.style.flexGrow = 1f;
            UiTheme.Text(row, value, UiTheme.SmallSize, UiTheme.Ink, true, TextAnchor.MiddleRight);
            col.Add(row);
        }
        table.Add(col);
    }

    private void PopPanel(VisualElement holder)
    {
        float start = Time.unscaledTime;
        holder.schedule.Execute(() =>
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.28f);
            float s = t < 0.6f ? Mathf.Lerp(0.85f, 1.12f, t / 0.6f) : Mathf.Lerp(1.12f, 1f, (t - 0.6f) / 0.4f);
            holder.style.scale = new Scale(new Vector3(s, s, 1f));
            holder.style.opacity = Mathf.Clamp01(t * 4f);
        }).Every(16).Until(() => Time.unscaledTime - start > 0.3f);
    }

    private void PopStar(VisualElement star, int index)
    {
        star.style.scale = new Scale(Vector3.zero);
        float start = Time.unscaledTime + 0.3f + index * _starStep;
        star.schedule.Execute(() =>
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.25f);
            float s = t <= 0f ? 0f : t < 0.6f ? Mathf.Lerp(0f, 1.25f, t / 0.6f) : Mathf.Lerp(1.25f, 1f, (t - 0.6f) / 0.4f);
            star.style.scale = new Scale(new Vector3(s, s, 1f));
        }).Every(16).Until(() => Time.unscaledTime - start > 0.3f);
        star.schedule.Execute(() => AudioDirector.Play(Sfx.Pickup, 0.6f, 1f + index * 0.2f)).StartingIn((long)((0.3f + index * _starStep) * 1000f));
    }

    // Run-and-observe hook (ScreenshotOnArg --ui win|fail): shows the screen with sample numbers
    private void DebugShow(string screen)
    {
        if (screen != "win" && screen != "fail") return;
        bool win = screen == "win";
        Show(new RunStats { Outcome = win ? RunOutcome.Won : RunOutcome.LostTimeUp, Score = win ? 640 : 190, Delivered = win ? 9 : 4, Lost = win ? 1 : 3, StarPoints = new[] { 300, 450, 600 }, Boxed = win ? 10 : 5, Crashes = win ? 2 : 7, Dropped = 1, TopSpeedKmh = 96f });
    }

    private void Update()
    {
        if (!_shown || _armed) return;
        _guardLeft -= Time.unscaledDeltaTime;
        if (_guardLeft <= 0f) { _armed = true; _input.Nav = _nav; }
    }

    // Retry: same seats and devices, straight to the countdown
    private void Retry()
    {
        SeatMemory.RequestRetry();
        Reload();
    }

    // Next shift: the same seats, straight to the countdown of the next shift (story 019)
    private void NextShift()
    {
        ShiftChoice.Picked = _shiftEnd.Next;
        SeatMemory.RequestRetry();
        Reload();
    }

    // Back to the city select (story 019)
    private void Cities()
    {
        SeatMemory.Clear();
        ShiftChoice.OpenCitySelect = true;
        SceneManager.LoadScene(_menuScene);
    }

    private void ChangeSeats()
    {
        SeatMemory.Clear();
        Reload();
    }

    private void MainMenu()
    {
        SeatMemory.Clear();
        SceneManager.LoadScene(_menuScene);
    }

    private static void Reload() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);
}
