using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Look of the Rush bar (story 009): a tall bar on the driver's left edge, clear of the speed readout (top left),
/// the timer (top right), the kitchen gauge and the progress bar (bottom centre). Shared by <see cref="DriverHud"/> and <see cref="RushHud"/>.
/// </summary>
[System.Serializable]
public class RushBarStyle
{
    [Header("Texts (short: the bar is narrow)")]
    public string title = "RUSH";
    [Tooltip("Shown when the meter holds enough to boost.")]
    public string readyLabel = "BOOST!";
    public string boostLabel = "TURBO!";
    [Tooltip("Flashed when the boost button is pressed with too little Rush.")]
    public string deniedLabel = "NEED RUSH";
    [Tooltip("Seconds the denied text stays.")]
    public float deniedSeconds = 1f;
    [Tooltip("Font size of the title and status text.")]
    public int fontSize = 22;

    [Header("Place (px from the driver's view)")]
    public float edgeMargin = 24f;
    [Tooltip("Distance of the bar's bottom from the bottom of the view; above the progress bar.")]
    public float barBottom = 72f;
    public float barWidth = 30f;
    public float barHeight = 220f;

    [Header("Colours")]
    public Color backColor = new Color(0f, 0f, 0f, 0.55f);
    [Tooltip("Fill while the meter is below the boost threshold.")]
    public Color fillColor = new Color(0.65f, 0.4f, 0.15f);
    [Tooltip("Fill once a boost is possible.")]
    public Color readyColor = new Color(1f, 0.6f, 0.1f);
    public Color boostColor = new Color(1f, 0.95f, 0.5f);
    public Color deniedColor = new Color(1f, 0.3f, 0.25f);
    public Color markerColor = Color.white;
    [Tooltip("Colour of the title: orange, unlike the kitchen gauge's green.")]
    public Color titleColor = new Color(1f, 0.6f, 0.1f);
    public Color textColor = new Color(1f, 0.97f, 0.88f);
}

/// <summary>
/// Builds the Rush bar into a UI Toolkit root and keeps it up to date, in the alpha paper style: a cream chip with an ink
/// border holding the title, a tall inked tube that fills from the bottom (a notch marks the boost threshold) and a status
/// pill (ready, turbo, or "need Rush" after a refused press). Hidden in the Calm profile.
/// </summary>
public class RushBarView
{
    private readonly RushBarStyle _style;
    private readonly RushMeter _rush;
    private readonly TruckController _truck;
    private readonly VisualElement _holder;
    private readonly VisualElement _fill;
    private readonly VisualElement _pill;
    private readonly Label _status;
    private float _deniedUntil;

    /// <summary>Adds the bar to <paramref name="root"/>.</summary>
    public RushBarView(VisualElement root, RushBarStyle style, RushMeter rush, TruckController truck)
    {
        _style = style;
        _rush = rush;
        _truck = truck;
        float sc = UiTheme.Scale;
        VisualElement face = UiTheme.MakePanel(root, out _holder, -1f, 22f, 5f);
        _holder.style.position = Position.Absolute;
        _holder.style.left = style.edgeMargin;
        _holder.style.bottom = style.barBottom;
        face.style.alignItems = Align.Center;
        face.style.paddingTop = 8f * sc; face.style.paddingBottom = 12f * sc;
        face.style.paddingLeft = face.style.paddingRight = 14f * sc;

        UiTheme.Text(face, style.title, 24, UiTheme.AccentDark, true, TextAnchor.MiddleCenter);

        VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.width = style.barWidth;
        bar.style.height = style.barHeight;
        bar.style.marginTop = 4f * sc; bar.style.marginBottom = 8f * sc;
        bar.style.backgroundColor = UiTheme.PanelAlt;
        UiTheme.Border(bar, 3f, UiTheme.Ink);
        UiTheme.Radius(bar, 14f);
        bar.style.overflow = Overflow.Hidden;
        face.Add(bar);

        _fill = new VisualElement { pickingMode = PickingMode.Ignore };
        _fill.style.position = Position.Absolute;
        _fill.style.left = 0f;
        _fill.style.right = 0f;
        _fill.style.bottom = 0f;
        bar.Add(_fill);

        // The boost threshold: an ink notch across the tube
        VisualElement marker = new VisualElement { pickingMode = PickingMode.Ignore };
        marker.style.position = Position.Absolute;
        marker.style.left = 0f;
        marker.style.right = 0f;
        marker.style.bottom = Length.Percent(rush.BoostMinLevel * 100f);
        marker.style.height = 4f * sc;
        marker.style.backgroundColor = UiTheme.Ink;
        bar.Add(marker);

        _pill = new VisualElement { pickingMode = PickingMode.Ignore };
        _pill.style.minWidth = 96f * sc;
        UiTheme.Border(_pill, 3f, UiTheme.Ink);
        UiTheme.Radius(_pill, 40f);
        _pill.style.paddingLeft = _pill.style.paddingRight = 10f * sc;
        _pill.style.paddingTop = _pill.style.paddingBottom = 2f * sc;
        _status = UiTheme.Text(_pill, "", 22, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        face.Add(_pill);

        truck.OnBoostDenied += Denied;
    }

    /// <summary>Stops listening to the truck.</summary>
    public void Dispose() => _truck.OnBoostDenied -= Denied;

    private void Denied() => _deniedUntil = Time.unscaledTime + _style.deniedSeconds;

    /// <summary>Refreshes the bar; call every frame.</summary>
    public void Update()
    {
        _holder.style.display = _rush.Enabled ? DisplayStyle.Flex : DisplayStyle.None;
        _fill.style.height = Length.Percent(_rush.Level * 100f);
        bool denied = Time.unscaledTime < _deniedUntil;
        bool ready = _rush.CanBoost;
        bool boosting = _truck.IsBoosting;
        _fill.style.backgroundColor = boosting ? _style.boostColor : ready ? _style.readyColor : _style.fillColor;
        string text = boosting ? _style.boostLabel : denied ? _style.deniedLabel : ready ? _style.readyLabel : string.Empty;
        _status.text = text;
        _pill.style.visibility = text.Length > 0 ? Visibility.Visible : Visibility.Hidden;
        _pill.style.backgroundColor = boosting ? UiTheme.Success : denied ? UiTheme.Danger : UiTheme.Accent;
        _status.style.color = boosting ? UiTheme.Ink : UiTheme.TextInverse;
    }
}
