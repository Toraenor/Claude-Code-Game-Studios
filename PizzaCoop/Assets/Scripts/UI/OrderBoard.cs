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

    [Header("Text")]
    [SerializeField] private string _title = "ORDERS";
    [SerializeField] private string _todoText = "TO DO";
    [SerializeField] private string _boxedText = "BOXED";
    [Tooltip("Shown while the order's box lies on the floor (story 005).")]
    [SerializeField] private string _spilledText = "ON THE FLOOR";
    [SerializeField] private int _titleSize = 26;
    [SerializeField] private int _nameSize = 22;
    [SerializeField] private int _detailSize = 15;
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _todoColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private Color _boxedColor = new Color(0.45f, 1f, 0.55f);
    [SerializeField] private Color _spilledColor = new Color(1f, 0.42f, 0.36f);

    [Header("Layout")]
    [SerializeField] private float _margin = 24f;
    [SerializeField] private float _width = 300f;
    [SerializeField] private float _padding = 12f;
    [SerializeField] private Color _backColor = new Color(0.1f, 0.07f, 0.06f, 0.8f);

    private Label[] _status;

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
        board.style.backgroundColor = _backColor;
        root.Add(board);
        board.Add(MakeLabel(_title, _titleSize, _textColor));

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

    private void OnDestroy()
    {
        if (_kitchen != null && _kitchen.Orders != null) _kitchen.Orders.Changed -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < _status.Length; i++)
        {
            OrderStatus status = _kitchen.Orders.Orders[i].Status;
            _status[i].text = status == OrderStatus.Boxed ? _boxedText : status == OrderStatus.Spilled ? _spilledText : _todoText;
            _status[i].style.color = status == OrderStatus.Boxed ? _boxedColor : status == OrderStatus.Spilled ? _spilledColor : _todoColor;
        }
    }

    private static Label MakeLabel(string text, int size, Color color)
    {
        Label label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.color = color;
        return label;
    }
}
