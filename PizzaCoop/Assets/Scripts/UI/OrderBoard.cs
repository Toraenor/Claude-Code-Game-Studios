using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The order board: the open orders, one ticket per row: its name, whether it is to do, boxed or on the floor, and its
/// toppings as icons only (story 020; an ingredient without an icon shows its name).
/// A delivered or lost order's row goes to the order that replaces it, marked as new for a moment (story 018). In the
/// city each row is a waiting customer: it carries their letter in their colour and a bar that shrinks with their wait,
/// red when it is nearly over, and the board shows the score and the time left.
/// Implements story-003 (design/game-brief.md, MVP feature 5 and "an order board both see").
/// Built in code with UI Toolkit; it only reads the orders, never changes them.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class OrderBoard : MonoBehaviour
{
    [Tooltip("Scene link: the kitchen whose orders are shown.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link, optional (story 008): the delivery run. When set, the rows are its customers and the board also shows the score and the time left.")]
    [SerializeField] private DeliveryRun _deliveries;

    [Header("Text")]
    [SerializeField] private string _title = "ORDERS";
    [SerializeField] private string _todoText = "TO DO";
    [SerializeField] private string _boxedText = "BOXED";
    [Tooltip("Shown while the order's box lies on the floor (story 005).")]
    [SerializeField] private string _spilledText = "FLOOR!";
    [Tooltip("Shown instead of BOXED once the box of the order is more than half cold (story 034).")]
    [SerializeField] private string _coldText = "COLD!";
    [Tooltip("Shown while a rival thief is after the order's customer (story 034).")]
    [SerializeField] private string _rivalText = "RIVAL!";
    [SerializeField] private Color _coldColor = new Color(0.55f, 0.78f, 1f);
    [Tooltip("Shown on an order that just came in.")]
    [SerializeField] private string _newText = "NEW!";
    [Tooltip("{0} = points scored.")]
    [SerializeField] private string _scoreFormat = "SCORE {0}";
    [Tooltip("{0} = minutes, {1} = seconds left.")]
    [SerializeField] private string _timeFormat = "TIME {0}:{1:00}";
    [SerializeField] private int _titleSize = 26;
    [SerializeField] private int _nameSize = 22;
    [SerializeField] private int _detailSize = 15;
    [Tooltip("Size of the ingredient icons on a ticket, as a multiple of the name text size (story 020): about twice, so the shapes read at a glance.")]
    [SerializeField, Min(0.5f)] private float _iconToNameSize = 2f;
    [SerializeField] private Color _textColor = new Color(1f, 0.97f, 0.88f);
    [SerializeField] private Color _todoColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private Color _boxedColor = new Color(0.45f, 1f, 0.55f);
    [SerializeField] private Color _spilledColor = new Color(1f, 0.42f, 0.36f);
    [Tooltip("Time left (s) at or below which the clock turns to the spilled (warning) colour.")]
    [SerializeField] private float _warningSeconds = 20f;
    [Tooltip("How long a new order stands out (s).")]
    [SerializeField] private float _newSeconds = 1f;

    [Header("Layout")]
    [SerializeField] private float _margin = 24f;
    [SerializeField] private float _width = 300f;
    [SerializeField] private float _padding = 12f;
    [SerializeField] private Color _backColor = new Color(0.1f, 0.07f, 0.06f, 0.8f);

    private class Row
    {
        public VisualElement Root;
        public Label Name, Status;
        public VisualElement Icons;   // story 020: the ticket's ingredients
        public int Flag = -1;   // story 034: 0 none, 1 cold, 2 a rival is after them (-1 not shown yet)
        public VisualElement WaitFill;
        public int Order = -1;
        public float NewUntil = float.NegativeInfinity;
    }

    private Row[] _rows;
    private Label _scoreLabel;
    private Label _timeLabel;
    private int _shownScore = -1;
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
            _scoreLabel = MakeLabel("", _nameSize, _todoColor);
            _timeLabel = MakeLabel("", _nameSize, _textColor);
            board.Add(_scoreLabel);
            board.Add(_timeLabel);
        }

        _rows = new Row[_kitchen.Orders.Open.Count];
        for (int i = 0; i < _rows.Length; i++)
        {
            Row row = _rows[i] = new Row { Root = new VisualElement { pickingMode = PickingMode.Ignore } };
            row.Root.style.marginTop = _padding / 2f;
            UiTheme.Radius(row.Root, 10f);
            VisualElement line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignItems = Align.Center;
            row.Root.Add(line);
            if (_deliveries != null)
            {
                // The customer's letter on a disc in their colour, as on their beacon and their arrow
                VisualElement badge = UiParts.Circle(line, 34f * UiTheme.Scale, _deliveries.Tuning.ColorOf(i), 3f);
                badge.style.marginRight = 8f;
                badge.style.alignItems = Align.Center;
                badge.style.justifyContent = Justify.Center;
                badge.style.flexShrink = 0f;
                Label letter = MakeLabel(_deliveries.Tuning.LetterOf(i), _nameSize, UiTheme.Ink);
                letter.style.unityTextAlign = TextAnchor.MiddleCenter;
                letter.style.marginLeft = letter.style.marginRight = letter.style.marginTop = letter.style.marginBottom = 0f;
                letter.style.paddingLeft = letter.style.paddingRight = letter.style.paddingTop = letter.style.paddingBottom = 0f;
                letter.style.position = Position.Absolute;
                letter.style.left = letter.style.right = letter.style.top = letter.style.bottom = 0f;
                badge.Add(letter);
            }
            VisualElement left = new VisualElement { pickingMode = PickingMode.Ignore };
            left.style.flexGrow = 1f;
            // The text column ends before the status: it may shrink below its text, which then wraps inside it
            left.style.flexShrink = 1f;
            left.style.minWidth = 0f;
            left.Add(row.Name = MakeLabel("", _nameSize, _textColor));
            line.Add(left);
            line.Add(row.Status = MakeLabel("", _nameSize, _todoColor));
            row.Status.style.flexShrink = 0f;
            row.Status.style.marginLeft = 6f;
            if (_deliveries != null)
            {
                VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
                track.style.height = 8f;
                track.style.marginTop = 3f;
                track.style.backgroundColor = UiTheme.PanelAlt;
                UiTheme.Border(track, 2f, UiTheme.Ink); UiTheme.Radius(track, 5f);
                row.WaitFill = new VisualElement { pickingMode = PickingMode.Ignore };
                row.WaitFill.style.height = Length.Percent(100f);
                UiTheme.Radius(row.WaitFill, 4f);
                track.Add(row.WaitFill);
                row.Root.Add(track);
            }
            // Story 020: a ticket ends with its ingredients, under the name and the time left
            row.Icons = new VisualElement { pickingMode = PickingMode.Ignore };
            row.Icons.style.flexDirection = FlexDirection.Row;
            row.Icons.style.flexWrap = Wrap.Wrap;
            row.Icons.style.alignItems = Align.Center;
            row.Icons.style.marginTop = 3f;
            row.Root.Add(row.Icons);
            board.Add(row.Root);
        }
        _kitchen.Orders.Changed += Refresh;
        Refresh();
    }

    // The new rows, the wait bars, the score and the time left (the texts rewritten only when their numbers change)
    private void Update()
    {
        foreach (Row row in _rows)
            if (row.NewUntil > float.NegativeInfinity) ShowNew(row);
        if (_scoreLabel == null || !_deliveries.HasDestinations) return;
        for (int i = 0; i < _rows.Length && i < _deliveries.CustomerCount; i++)
        {
            int flag = Flag(i);
            if (flag != _rows[i].Flag && _rows[i].NewUntil == float.NegativeInfinity) ShowStatus(_rows[i]);
            float wait = Mathf.Max(0f, _deliveries.WaitLeft(i));
            _rows[i].WaitFill.style.width = Length.Percent(Mathf.Clamp01(wait / _deliveries.Tuning.patienceSeconds) * 100f);
            _rows[i].WaitFill.style.backgroundColor = wait <= _deliveries.Tuning.blinkSeconds ? UiTheme.Accent : UiTheme.Nav;
        }
        if (_deliveries.Score != _shownScore)
        {
            _shownScore = _deliveries.Score;
            _scoreLabel.text = string.Format(_scoreFormat, _shownScore);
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
        for (int i = 0; i < _rows.Length; i++)
        {
            Row row = _rows[i];
            int index = _kitchen.Orders.Open[i];
            Order order = _kitchen.Orders.Orders[index];
            if (row.Order != index)
            {
                if (row.Order >= 0) row.NewUntil = Time.time + _newSeconds;   // the orders of the start are not news
                row.Order = index;
                row.Name.text = _deliveries != null ? order.Recipe.name : (i + 1) + ". " + order.Recipe.name;
                ShowIngredients(row.Icons, order.Recipe);
            }
            ShowStatus(row);
        }
    }

    // Story 020: the ticket's ingredients as icons only, told apart by shape (a prepared one has its own); an ingredient
    // without an icon shows its name. The base (dough) is on every pizza and is not a topping, so it is never shown.
    private void ShowIngredients(VisualElement icons, Recipe recipe)
    {
        icons.Clear();
        float size = _nameSize * _iconToNameSize;   // in the name text's units, so the ratio holds on every board
        foreach (IngredientDefinition topping in recipe.toppings)
        {
            VisualElement item;
            if (topping.icon != null)
            {
                item = new VisualElement { pickingMode = PickingMode.Ignore };
                item.style.width = size;
                item.style.height = size;
                item.style.backgroundImage = new StyleBackground(topping.icon);
            }
            else item = MakeLabel(topping.displayName.ToLowerInvariant(), _detailSize, _textColor);
            item.style.flexShrink = 0f;
            item.style.marginRight = 6f * UiTheme.Scale;
            icons.Add(item);
        }
    }

    private void ShowStatus(Row row)
    {
        OrderStatus status = _kitchen.Orders.Orders[row.Order].Status;
        bool isNew = status == OrderStatus.ToDo && Time.time < row.NewUntil;
        row.Flag = Flag(System.Array.IndexOf(_rows, row));
        row.Status.text = isNew ? _newText : row.Flag == 2 ? _rivalText : status == OrderStatus.Boxed ? (row.Flag == 1 ? _coldText : _boxedText)
            : status == OrderStatus.Spilled ? _spilledText : _todoText;
        row.Status.style.color = UiTheme.OnPaper(!isNew && row.Flag == 2 ? _spilledColor : status == OrderStatus.Boxed ? (row.Flag == 1 ? _coldColor : _boxedColor)
            : status == OrderStatus.Spilled ? _spilledColor : _todoColor);
    }

    // Story 034: whether row i's customer has a rival after them (2) or a box gone cold (1), with a delivery run
    private int Flag(int i)
    {
        if (_deliveries == null || !_deliveries.HasDestinations || i < 0 || i >= _deliveries.CustomerCount) return 0;
        if (_deliveries.ThiefTarget == i) return 2;
        return _deliveries.ColdShareFor(i) > _deliveries.Tuning.coldShownAbove ? 1 : 0;
    }

    // A yellow row that fades, with a word, so it is not colour alone
    private void ShowNew(Row row)
    {
        float left = Mathf.Clamp01((row.NewUntil - Time.time) / _newSeconds);
        Color back = UiTheme.Success;
        back.a = Mathf.Sqrt(left);
        row.Root.style.backgroundColor = back;
        if (left > 0f) return;
        row.NewUntil = float.NegativeInfinity;
        ShowStatus(row);
    }

    // The board is a paper panel now: the serialized light colours are swapped for ink-on-cream ones (status stays readable by its word)
    private static Label MakeLabel(string text, int size, Color color)
    {
        Label label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityFontDefinition = UiTheme.FontDef();
        label.style.color = UiTheme.OnPaper(color);
        return label;
    }
}
