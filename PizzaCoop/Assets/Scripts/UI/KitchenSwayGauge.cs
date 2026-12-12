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
    private VisualElement _fill;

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

        VisualElement holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.style.position = Position.Absolute;
        holder.style.bottom = _bottom;
        holder.style.left = new Length(50f, LengthUnit.Percent);
        holder.style.marginLeft = -_width / 2f;
        holder.style.width = _width;
        root.Add(holder);

        _label = new Label(_calmText) { pickingMode = PickingMode.Ignore };
        _label.style.fontSize = _labelSize;
        _label.style.unityFontStyleAndWeight = FontStyle.Bold;
        _label.style.unityTextAlign = TextAnchor.MiddleCenter;
        _label.style.color = _textColor;
        holder.Add(_label);

        VisualElement bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.height = _height;
        bar.style.backgroundColor = _backColor;
        holder.Add(bar);

        _fill = new VisualElement { pickingMode = PickingMode.Ignore };
        _fill.style.height = _height;
        bar.Add(_fill);

        KitchenPhysicsTuning t = _physics.Tuning;
        VisualElement mark = new VisualElement { pickingMode = PickingMode.Ignore };
        mark.style.position = Position.Absolute;
        mark.style.left = Mathf.Clamp01(t.counterGrip / t.stumbleJolt) * _width - _markWidth / 2f;
        mark.style.top = -_markOverhang;
        mark.style.width = _markWidth;
        mark.style.height = _height + _markOverhang * 2f;
        mark.style.backgroundColor = _markColor;
        bar.Add(mark);
    }

    private void Update()
    {
        KitchenPhysicsTuning t = _physics.Tuning;
        float felt = _physics.Felt;
        _fill.style.width = Mathf.Clamp01(felt / t.stumbleJolt) * _width;
        bool sliding = felt > t.counterGrip;
        _fill.style.backgroundColor = felt > t.stumbleJolt ? _stumbleColor : sliding ? _slidingColor : _calmColor;
        _label.text = sliding ? _slidingText : _calmText;
    }
}
