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
/// Builds the Rush bar into a UI Toolkit root and keeps it up to date: the fill (rising from the bottom), a line at the
/// boost threshold, and the status text (ready, turbo, or "need Rush" after a refused press). Hidden in the Calm profile.
/// </summary>
public class RushBarView
{
    private readonly RushBarStyle _style;
    private readonly RushMeter _rush;
    private readonly TruckController _truck;
    private readonly VisualElement _holder;
    private readonly VisualElement _fill;
    private readonly Label _status;
    private float _deniedUntil;

    /// <summary>Adds the bar to <paramref name="root"/>.</summary>
    public RushBarView(VisualElement root, RushBarStyle style, RushMeter rush, TruckController truck)
    {
        _style = style;
        _rush = rush;
        _truck = truck;
        _holder = new VisualElement { pickingMode = PickingMode.Ignore };
        _holder.style.position = Position.Absolute;
        _holder.style.left = style.edgeMargin;
        _holder.style.bottom = style.barBottom;
        _holder.style.alignItems = Align.FlexStart;
        root.Add(_holder);

        Label title = MakeLabel(style.title, style.titleColor);
        _holder.Add(title);
        _status = MakeLabel(string.Empty, style.textColor);
        _holder.Add(_status);

        VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.width = style.barWidth;
        bar.style.height = style.barHeight;
        bar.style.backgroundColor = style.backColor;
        _holder.Add(bar);

        _fill = new VisualElement { pickingMode = PickingMode.Ignore };
        _fill.style.position = Position.Absolute;
        _fill.style.left = 0f;
        _fill.style.right = 0f;
        _fill.style.bottom = 0f;
        bar.Add(_fill);

        VisualElement marker = new VisualElement { pickingMode = PickingMode.Ignore };
        marker.style.position = Position.Absolute;
        marker.style.left = 0f;
        marker.style.right = 0f;
        marker.style.bottom = rush.BoostMinLevel * style.barHeight - 1f;
        marker.style.height = 3f;
        marker.style.backgroundColor = style.markerColor;
        bar.Add(marker);

        truck.OnBoostDenied += Denied;
    }

    private Label MakeLabel(string text, Color color)
    {
        Label label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.style.fontSize = _style.fontSize;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.color = color;
        UiTheme.HudText(label);
        return label;
    }

    /// <summary>Stops listening to the truck.</summary>
    public void Dispose() => _truck.OnBoostDenied -= Denied;

    private void Denied() => _deniedUntil = Time.unscaledTime + _style.deniedSeconds;

    /// <summary>Refreshes the bar; call every frame.</summary>
    public void Update()
    {
        _holder.style.display = _rush.Enabled ? DisplayStyle.Flex : DisplayStyle.None;
        _fill.style.height = _rush.Level * _style.barHeight;
        bool denied = Time.unscaledTime < _deniedUntil;
        bool ready = _rush.CanBoost;
        _fill.style.backgroundColor = _truck.IsBoosting ? _style.boostColor : ready ? _style.readyColor : _style.fillColor;
        _status.text = _truck.IsBoosting ? _style.boostLabel : denied ? _style.deniedLabel : ready ? _style.readyLabel : string.Empty;
        _status.style.color = denied && !_truck.IsBoosting ? _style.deniedColor : _style.textColor;
    }
}
