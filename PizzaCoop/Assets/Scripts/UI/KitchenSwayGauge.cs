using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The kitchen-sway gauge on the driver's HUD: a bar that shows the push the cook feels right now, with a mark
/// at the counter's grip, so the driver sees when things start sliding. The bar is full at the push that makes
/// the cook stumble. Implements story-005 (design/game-brief.md, MVP feature 3). Built in code with UI Toolkit;
/// it only reads <see cref="KitchenPhysics"/>, never changes it.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class KitchenSwayGauge : MonoBehaviour
{
    [Tooltip("Scene link: the kitchen physics on the truck.")]
    [SerializeField] private KitchenPhysics _physics;

    [Header("Text")]
    [SerializeField] private string _calmText = "KITCHEN";
    [Tooltip("Shown while the push is past the counter's grip.")]
    [SerializeField] private string _slidingText = "THINGS ARE SLIDING!";
    [SerializeField] private int _labelSize = 20;

    [Header("Look")]
    [SerializeField] private float _width = 360f;
    [SerializeField] private float _height = 20f;
    [Tooltip("Distance (px) of the gauge from the bottom of the driver's view; above the progress bar.")]
    [SerializeField] private float _bottom = 64f;
    [SerializeField] private float _markWidth = 4f;
    [SerializeField] private float _markOverhang = 6f;
    [SerializeField] private Color _backColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color _calmColor = new Color(0.49f, 1f, 0.54f);
    [Tooltip("Past the counter's grip: things start to slide.")]
    [SerializeField] private Color _slidingColor = new Color(1f, 0.8f, 0.3f);
    [Tooltip("Past the point where the cook stumbles.")]
    [SerializeField] private Color _stumbleColor = new Color(1f, 0.35f, 0.25f);
    [SerializeField] private Color _markColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);

    private Label _label;
    private VisualElement _fill, _face;

    private void Awake()
    {
        if (_physics == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("KitchenSwayGauge: the kitchen physics or the panel settings are not assigned. Use the KitchenSwayGauge prefab (Assets/Prefabs/KitchenSwayGauge.prefab) and link the truck's kitchen physics in the scene.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        float sc = UiTheme.Scale;
        VisualElement face = UiTheme.MakePanel(root, out VisualElement holder, -1f, 22f, 5f);
        holder.style.position = Position.Absolute;
        holder.style.bottom = _bottom;
        holder.style.left = new Length(50f, LengthUnit.Percent);
        holder.style.marginLeft = -_width / 2f;
        holder.style.width = _width;
        face.style.alignItems = Align.Stretch;
        face.style.paddingTop = 6f * sc; face.style.paddingBottom = 12f * sc;
        face.style.paddingLeft = face.style.paddingRight = 16f * sc;
        _face = face;

        _label = UiTheme.Text(face, _calmText, 22, UiTheme.AccentDark, true, TextAnchor.MiddleCenter);

        VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.height = _height;
        bar.style.marginTop = 2f * sc;
        bar.style.backgroundColor = UiTheme.PanelAlt;
        UiTheme.Border(bar, 3f, UiTheme.Ink);
        UiTheme.Radius(bar, 12f);
        bar.style.overflow = Overflow.Hidden;
        face.Add(bar);

        _fill = new VisualElement { pickingMode = PickingMode.Ignore };
        _fill.style.height = Length.Percent(100f);
        bar.Add(_fill);

        // The counter's grip: an ink notch across the tube
        KitchenPhysicsTuning t = _physics.Tuning;
        VisualElement mark = new VisualElement { pickingMode = PickingMode.Ignore };
        mark.style.position = Position.Absolute;
        mark.style.left = Length.Percent(Mathf.Clamp01(t.counterGrip / t.stumbleJolt) * 100f);
        mark.style.top = 0f; mark.style.bottom = 0f;
        mark.style.width = 4f * sc;
        mark.style.backgroundColor = UiTheme.Ink;
        bar.Add(mark);
    }

    private void Update()
    {
        KitchenPhysicsTuning t = _physics.Tuning;
        float felt = _physics.Felt;
        _fill.style.width = Length.Percent(Mathf.Clamp01(felt / t.stumbleJolt) * 100f);
        bool sliding = felt > t.counterGrip, stumble = felt > t.stumbleJolt;
        _fill.style.backgroundColor = stumble ? UiTheme.Danger : sliding ? UiTheme.Success : UiTheme.Nav;   // blue calm, yellow sliding, red stumble; the words say it too
        _label.text = sliding ? _slidingText : _calmText;
        _label.style.color = stumble ? UiTheme.Danger : UiTheme.AccentDark;
        _face.style.backgroundColor = sliding ? UiTheme.Success : UiTheme.Panel;
    }
}
