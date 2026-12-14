using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The order board: the run's orders, each with its toppings and whether it is still to do or boxed.
/// Implements story-003 (design/game-brief.md, MVP feature 5 and "an order board both see").
/// Built in code with UI Toolkit; it only reads the orders, never changes them.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class OrderBoard : MonoBehaviour
{
    [Tooltip("Scene link: the kitchen whose orders are shown.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link, optional (story 008): the delivery run. When set, the board also shows which delivery is current and the time left.")]
    [SerializeField] private DeliveryRun _deliveries;

    [Header("Text")]
    [SerializeField] private string _title = "ORDERS";
    [SerializeField] private string _todoText = "TO DO";
    [SerializeField] private string _boxedText = "BOXED";
    [Tooltip("Shown while the order's box lies on the floor (story 005).")]
    [SerializeField] private string _spilledText = "ON THE FLOOR";
    [SerializeField] private string _deliveredText = "DELIVERED";
    [Tooltip("{0} = the current delivery, {1} = deliveries in the run.")]
    [SerializeField] private string _deliveryFormat = "DELIVERY {0} / {1}";
    [Tooltip("{0} = minutes, {1} = seconds left.")]
    [SerializeField] private string _timeFormat = "TIME {0}:{1:00}";
    [SerializeField] private int _titleSize = 26;
    [SerializeField] private int _nameSize = 22;
    [SerializeField] private int _detailSize = 15;
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _todoColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private Color _boxedColor = new Color(0.45f, 1f, 0.55f);
    [SerializeField] private Color _spilledColor = new Color(1f, 0.42f, 0.36f);
    [SerializeField] private Color _deliveredColor = new Color(0.6f, 0.8f, 1f);
    [Tooltip("Time left (s) at or below which the clock turns to the spilled (warning) colour.")]
    [SerializeField] private float _warningSeconds = 20f;

    [Header("Layout")]
    [SerializeField] private float _margin = 24f;
    [SerializeField] private float _width = 300f;
    [SerializeField] private float _padding = 12f;
    [SerializeField] private Color _backColor = new Color(0.1f, 0.07f, 0.06f, 0.8f);

    private Label[] _status;
    private Label _deliveryLabel;
    private Label _timeLabel;
    private int _shownDelivery = -1;
    private int _shownSeconds = -1;

    private void Awake()
    {
        if (_kitchen == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("OrderBoard: the kitchen or the panel settings are not assigned. Use the OrderBoard prefab (Assets/Prefabs/OrderBoard.prefab) and link its kitchen in the scene.", this);
            enabled = false;
        }
    }

    // Start, not OnEnable: the kitchen draws its orders in its own Awake
    private void Start()
    {
        if (_kitchen.Orders == null)
        {
            enabled = false;   // the kitchen has already logged what is missing
            return;
        }
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        VisualElement board = new VisualElement { pickingMode = PickingMode.Ignore };
        board.style.position = Position.Absolute;
        board.style.right = _margin;
        board.style.top = _margin;
        board.style.width = _width;
        board.style.paddingLeft = board.style.paddingRight = board.style.paddingTop = board.style.paddingBottom = _padding;
        board.style.backgroundColor = UiTheme.Panel;
        UiTheme.Border(board, 4f, UiTheme.Ink);
        UiTheme.Radius(board, 24f);
        root.Add(board);
        board.Add(MakeLabel(_title, _titleSize, _textColor));
        if (_deliveries != null)
        {
            _deliveryLabel = MakeLabel("", _nameSize, _todoColor);
            _timeLabel = MakeLabel("", _nameSize, _textColor);
            board.Add(_deliveryLabel);
            board.Add(_timeLabel);
        }

        OrderList orders = _kitchen.Orders;
        _status = new Label[orders.Orders.Count];
        for (int i = 0; i < orders.Orders.Count; i++)
        {
            Order order = orders.Orders[i];
            VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.marginTop = _padding / 2f;
            VisualElement left = new VisualElement { pickingMode = PickingMode.Ignore };
            left.Add(MakeLabel((i + 1) + ". " + order.Recipe.name, _nameSize, _textColor));
            left.Add(MakeLabel(string.Join(", ", order.Recipe.toppings.Select(t => t.ToString().ToLowerInvariant())), _detailSize, _textColor));
            row.Add(left);
            _status[i] = MakeLabel("", _nameSize, _todoColor);
            row.Add(_status[i]);
            board.Add(row);
        }
        orders.Changed += Refresh;
        Refresh();
    }

    // The current delivery and the time left, rewritten only when their numbers change
    private void Update()
    {
        if (_deliveryLabel == null || !_deliveries.HasCurrent) return;
        int current = Mathf.Min(_deliveries.Delivered + 1, _deliveries.Total);
        if (current != _shownDelivery)
        {
            _shownDelivery = current;
            _deliveryLabel.text = string.Format(_deliveryFormat, current, _deliveries.Total);
        }
        float left = _deliveries.TimeLeft;
        int whole = Mathf.CeilToInt(left);
        if (whole != _shownSeconds)
        {
            _shownSeconds = whole;
            _timeLabel.text = string.Format(_timeFormat, whole / 60, whole % 60);
        }
        _timeLabel.style.color = UiTheme.OnPaper(left <= _warningSeconds ? _spilledColor : _textColor);
    }

    private void OnDestroy()
    {
        if (_kitchen != null && _kitchen.Orders != null) _kitchen.Orders.Changed -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < _status.Length; i++)
        {
            OrderStatus status = _kitchen.Orders.Orders[i].Status;
            _status[i].text = status == OrderStatus.Boxed ? _boxedText : status == OrderStatus.Spilled ? _spilledText : status == OrderStatus.Delivered ? _deliveredText : _todoText;
            _status[i].style.color = UiTheme.OnPaper(status == OrderStatus.Boxed ? _boxedColor : status == OrderStatus.Spilled ? _spilledColor : status == OrderStatus.Delivered ? _deliveredColor : _todoColor);
        }
    }

    // The board is a paper panel now: the serialized light colours are swapped for ink-on-cream ones (status stays readable by its word)
    private static Label MakeLabel(string text, int size, Color color)
    {
        Label label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityFontDefinition = UiTheme.FontDef(true);
        label.style.color = UiTheme.OnPaper(color);
        return label;
    }
}
