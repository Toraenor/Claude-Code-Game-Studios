using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Labels drawn over the kitchen: the prompt over the cook (what the act button does now; off by default since
/// 2026-12-20, when a warm glow on the thing the cook would use took its place), the kitchen's short messages
/// ("Raw! Bake it first"), the oven's state (BAKING / READY! / BURNT!), and a badge over the rack: a pizza with the
/// number of boxed pizzas waiting in it, hidden when it is empty and red when it is full (the user's request of 2026-12-20).
/// Implements story-003 (design/game-brief.md, MVP feature 5). Built in code with UI Toolkit; each
/// label follows a point in the world through the given camera.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class CookPrompt : MonoBehaviour
{
    [Tooltip("Scene link: the kitchen.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link: the camera the kitchen is seen through.")]
    [SerializeField] private Camera _camera;

    [Header("Text")]
    [Tooltip("Show what the act button does over the cook's head. Off: the glow on the station or item says it (the user's choice, 2026-12-20).")]
    [SerializeField] private bool _showActPrompt;
    [SerializeField] private string _bakingText = "BAKING";
    [SerializeField] private string _readyText = "READY!";
    [SerializeField] private string _burntText = "BURNT!";
    [SerializeField] private int _promptSize = 20;
    [SerializeField] private int _messageSize = 24;
    [SerializeField] private int _ovenSize = 20;
    [SerializeField] private Color _promptColor = new Color(1f, 0.97f, 0.88f);
    [Tooltip("A prompt that only says why nothing can be done.")]
    [SerializeField] private Color _hintColor = new Color(0.75f, 0.72f, 0.68f);
    [SerializeField] private Color _goodColor = new Color(0.49f, 1f, 0.54f);
    [SerializeField] private Color _badColor = new Color(1f, 0.42f, 0.36f);
    [SerializeField] private Color _backColor = new Color(0.1f, 0.07f, 0.06f, 0.75f);

    [Header("Rack badge")]
    [Tooltip("The pizza drawn on the badge over the rack, which counts the boxed pizzas in it (set by KitchenSceneBuilder).")]
    [SerializeField] private Sprite _rackIcon;
    [Tooltip("Size of the badge's pizza, in panel pixels.")]
    [SerializeField] private float _rackIconSize = 44f;
    [SerializeField] private int _rackCountSize = 20;
    [Tooltip("Colour of the count when the rack is full and cannot take another box.")]
    [SerializeField] private Color _rackFullColor = new Color(0.847f, 0.251f, 0.18f);

    [Header("Placement (metres above the floor)")]
    [SerializeField] private float _promptHeight = 1.7f;
    [SerializeField] private float _messageHeight = 2.1f;
    [SerializeField] private float _ovenLabelHeight = 1.6f;
    [Tooltip("The rack badge sits this high over the rack's far edge, away from the aisle, above a full pile of boxes.")]
    [SerializeField] private float _rackBadgeHeight = 1.3f;

    private CookController _cook;
    private Label _prompt;
    private Label _message;
    private Label _oven;
    private VisualElement _rackBadge;
    private Label _rackCount;
    // The label shows the oven's stage (story 020: the oven is a machine; a layout without one shows no label)
    private OvenMachine _ovenMachine;
    private float _messageLeft;

    private void Awake()
    {
        if (_kitchen == null || _camera == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("CookPrompt: the kitchen, the camera or the panel settings are not assigned. Use the CookPrompt prefab (Assets/Prefabs/CookPrompt.prefab) and link its kitchen and camera in the scene.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        _cook = _kitchen.GetComponentInChildren<CookController>();
        _ovenMachine = _kitchen.Machines?.OfType<OvenMachine>().FirstOrDefault();
        if (_kitchen.Orders == null || _cook == null)
        {
            enabled = false;   // the kitchen has already logged what is missing
            return;
        }
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;
        _prompt = MakeLabel(root, _promptSize);
        _message = MakeLabel(root, _messageSize);
        _oven = MakeLabel(root, _ovenSize);
        _message.style.display = DisplayStyle.None;
        _rackBadge = MakeRackBadge(root);
        _kitchen.Said += Show;
    }

    private void OnDestroy()
    {
        if (_kitchen != null) _kitchen.Said -= Show;
    }

    private void Show(string text, bool good)
    {
        _message.text = text;
        _message.style.color = UiTheme.OnPaper(good ? _goodColor : _badColor);
        _message.style.display = DisplayStyle.Flex;
        _messageLeft = _kitchen.Tuning.messageSeconds;
    }

    private void LateUpdate()
    {
        Vector3 cookWorld = _cook.transform.position;

        KitchenAction? action = _showActPrompt ? _cook.Current : null;
        _prompt.style.display = action.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        if (action.HasValue)
        {
            _prompt.text = action.Value.Label;
            _prompt.style.color = UiTheme.OnPaper(action.Value.Run != null ? _promptColor : _hintColor);
            Place(_prompt, cookWorld + _kitchen.transform.up * _promptHeight);
        }

        _messageLeft -= Time.deltaTime;
        if (_messageLeft <= 0f) _message.style.display = DisplayStyle.None;
        else Place(_message, cookWorld + _kitchen.transform.up * _messageHeight);

        OvenSlot oven = _ovenMachine != null ? _ovenMachine.Slot : null;
        _oven.style.display = oven == null || oven.IsEmpty ? DisplayStyle.None : DisplayStyle.Flex;
        if (oven != null && !oven.IsEmpty)
        {
            _oven.text = oven.Stage == PizzaStage.Burnt ? _burntText : oven.Stage == PizzaStage.Baked ? _readyText : _bakingText;
            _oven.style.color = UiTheme.OnPaper(_ovenMachine.StatusColor);
            Place(_oven, _ovenMachine.transform.position + _kitchen.transform.up * _ovenLabelHeight);
        }

        int boxes = _kitchen.BoxesInRack;
        bool badge = _rackBadge != null && boxes > 0;
        if (_rackBadge != null) _rackBadge.style.display = badge ? DisplayStyle.Flex : DisplayStyle.None;
        if (badge)
        {
            _rackCount.text = boxes.ToString();
            _rackCount.style.color = boxes >= _kitchen.Rack.Slots.Length ? _rackFullColor : UiTheme.Ink;
            // Over the rack's far edge, away from the aisle the cook walks, so it hides neither the boxes nor the cook
            Rect rack = _kitchen.Rack.Footprint;
            float edge = rack.center.x < _kitchen.Floor.center.x ? rack.xMin : rack.xMax;
            Place(_rackBadge, _kitchen.transform.TransformPoint(new Vector3(edge, _rackBadgeHeight, rack.center.y)));
        }
    }

    // A pizza with the count on a small round chip over its lower right edge; none without a pizza icon
    private VisualElement MakeRackBadge(VisualElement root)
    {
        if (_rackIcon == null)
        {
            Debug.LogWarning("CookPrompt: no rack icon is assigned, so the rack shows no count. Run PizzaRush/Create Kitchen Prefabs.", this);
            return null;
        }
        VisualElement badge = new VisualElement { pickingMode = PickingMode.Ignore };
        badge.style.position = Position.Absolute;
        badge.style.width = badge.style.height = _rackIconSize;
        badge.style.backgroundImage = new StyleBackground(_rackIcon);
        badge.style.translate = new Translate(new Length(-50f, LengthUnit.Percent), new Length(-100f, LengthUnit.Percent));

        _rackCount = new Label { pickingMode = PickingMode.Ignore };
        _rackCount.style.position = Position.Absolute;
        _rackCount.style.right = -_rackIconSize * 0.2f;
        _rackCount.style.bottom = -_rackIconSize * 0.15f;
        _rackCount.style.minWidth = _rackCount.style.height = _rackCountSize * 1.5f;
        _rackCount.style.fontSize = _rackCountSize;
        _rackCount.style.unityFontStyleAndWeight = FontStyle.Bold;
        _rackCount.style.unityFontDefinition = UiTheme.FontDef();
        _rackCount.style.unityTextAlign = TextAnchor.MiddleCenter;
        _rackCount.style.backgroundColor = UiTheme.Panel;
        UiTheme.Border(_rackCount, 2f, UiTheme.Ink);
        UiTheme.Radius(_rackCount, _rackCountSize * 0.75f);
        _rackCount.style.paddingLeft = _rackCount.style.paddingRight = 3f;
        _rackCount.style.paddingTop = _rackCount.style.paddingBottom = 0f;
        badge.Add(_rackCount);
        root.Add(badge);
        return badge;
    }

    // Centres the label just above a world point
    private void Place(VisualElement label, Vector3 world)
    {
        // Panel coordinates are for the whole screen; the root may be confined to one half of it
        Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(label.panel, world, _camera) - label.parent.worldBound.position;
        label.style.left = p.x;
        label.style.top = p.y;
    }

    private Label MakeLabel(VisualElement root, int size)
    {
        Label label = new Label { pickingMode = PickingMode.Ignore };
        label.style.position = Position.Absolute;
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        // Paper chip (design/art/alpha-ui-style.md section 5): cream face, ink text, ink outline
        label.style.backgroundColor = UiTheme.Panel;
        label.style.color = UiTheme.Ink;
        label.style.unityFontDefinition = UiTheme.FontDef();
        UiTheme.Border(label, 3f, UiTheme.Ink);
        UiTheme.Radius(label, 18f);
        label.style.paddingLeft = label.style.paddingRight = 14f;
        label.style.paddingTop = label.style.paddingBottom = 4f;
        label.style.translate = new Translate(new Length(-50f, LengthUnit.Percent), new Length(-100f, LengthUnit.Percent));
        root.Add(label);
        return label;
    }
}
