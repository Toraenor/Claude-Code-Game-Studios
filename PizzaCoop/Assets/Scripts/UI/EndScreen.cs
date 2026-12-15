using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>How a run ended.</summary>
public enum RunOutcome
{
    /// <summary>Crossed the finish before the deadline with every order boxed in the rack.</summary>
    Won,
    /// <summary>Crossed the finish with orders missing from the rack.</summary>
    LostOrdersMissing,
    /// <summary>The deadline ran out before the finish.</summary>
    LostTimeUp,
}

/// <summary>
/// The end screen (design/ux/alpha-player-flow.md section 6, design/art/alpha-ui-style.md section 5): result heading with
/// an icon, 0-3 stars, one line saying why, a Driver and a Cook column of stats, and Retry (default, same seats and devices),
/// Change Seats and Main Menu. Buttons ignore input for the first <c>_inputGuard</c> seconds so a mashed button does not skip the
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
    [Tooltip("{0} = pizzas boxed in the rack, {1} = pizzas ordered.")]
    [SerializeField] private string _missingLine = "Arrived with only {0} of {1} pizzas boxed";
    [SerializeField] private string _timeUpLine = "Too late! The customers gave up";

    private MenuInput _input;
    private UiNav _nav;
    private VisualElement _layer;
    private VisualElement _panelFace;
    private float _guardLeft;
    private bool _shown, _armed;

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

    /// <summary>Shows the screen for this run.</summary>
    public void Show(RunStats stats)
    {
        bool won = stats.Outcome == RunOutcome.Won;
        _layer.Clear();
        _layer.style.backgroundColor = won ? UiTheme.Scrim : UiTheme.ScrimFail;
        _nav = new UiNav();

        VisualElement face = UiTheme.MakePanel(_layer, out VisualElement holder, 1000f, 28f, 8f);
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

        // Stars
        int stars = stats.Stars();
        VisualElement starRow = new VisualElement { pickingMode = PickingMode.Ignore };
        starRow.style.flexDirection = FlexDirection.Row;
        starRow.style.marginTop = 6f * UiTheme.Scale;
        for (int i = 0; i < RunStats.MaxStars; i++)
        {
            VisualElement star = UiParts.Star(starRow, 86f, i < stars);
            star.style.marginLeft = star.style.marginRight = 8f * UiTheme.Scale;
            if (i < stars && !GameSettings.ReduceEffects) PopStar(star, i);
        }
        face.Add(starRow);
        UiTheme.Text(face, stars + " / " + RunStats.MaxStars + " stars", UiTheme.SmallSize, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        string why = stats.Outcome == RunOutcome.Won ? _winLine : stats.Outcome == RunOutcome.LostTimeUp ? _timeUpLine : string.Format(_missingLine, stats.Boxed, stats.Ordered);
        Label line = UiTheme.Text(face, why, UiTheme.BodySize - 2, UiTheme.Ink, false, TextAnchor.MiddleCenter);
        line.style.marginTop = 4f * UiTheme.Scale; line.style.marginBottom = 10f * UiTheme.Scale;

        // Stats: Driver | Cook
        VisualElement table = new VisualElement { pickingMode = PickingMode.Ignore };
        table.style.flexDirection = FlexDirection.Row;
        table.style.alignSelf = Align.Stretch;
        Column(table, "DRIVER", UiTheme.Accent, ("Crashes", stats.Crashes.ToString()), ("Top speed", Mathf.RoundToInt(stats.TopSpeedKmh) + " km/h"));
        Column(table, "COOK", UiTheme.Nav, ("Dropped", stats.Dropped.ToString()), ("Pizzas boxed", stats.Boxed + " / " + stats.Ordered));
        face.Add(table);
        if (stats.Total > 0)
        {
            VisualElement totals = UiTheme.Text(face, "Deliveries " + stats.Delivered + " / " + stats.Total + "     Time left " + Mathf.CeilToInt(stats.TimeLeft) + " s", UiTheme.BodySize - 2, UiTheme.Ink, true, TextAnchor.MiddleCenter);
            totals.style.marginTop = 8f * UiTheme.Scale; totals.style.marginBottom = 12f * UiTheme.Scale;
        }

        VisualElement buttons = new VisualElement { pickingMode = PickingMode.Ignore };
        buttons.style.flexDirection = FlexDirection.Row;
        buttons.style.justifyContent = Justify.Center;
        face.Add(buttons);
        _nav.AddButton(buttons, "RETRY", Retry, true, 260f, 70f, 26).Holder.style.marginRight = 22f * UiTheme.Scale;
        _nav.AddButton(buttons, "CHANGE SEATS", ChangeSeats, false, 340f, 70f, 26).Holder.style.marginRight = 22f * UiTheme.Scale;
        _nav.AddButton(buttons, "MAIN MENU", MainMenu, false, 300f, 70f, 26);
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
        Show(new RunStats { Outcome = win ? RunOutcome.Won : RunOutcome.LostTimeUp, Delivered = win ? 6 : 4, Total = 6, Boxed = 3, Ordered = 6, Crashes = win ? 2 : 7, Dropped = 1, TimeLeft = win ? 34f : 0f, TopSpeedKmh = 96f });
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
