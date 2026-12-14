using UnityEngine;
using UnityEngine.InputSystem;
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
/// The end screen: says whether the run was won or lost and why, and restarts the run (reloads the scene,
/// back to the join screen) when the Start button is pressed. Implements story-005 (design/game-brief.md,
/// Goal and fail state); the reasons are those of finish() in prototypes/pizza-rush-2/index.html.
/// Built in code with UI Toolkit. Per-player stats and stars are story 008's.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class EndScreen : MonoBehaviour
{
    [Header("Input (Lobby map of Assets/Input/PizzaRushControls)")]
    [Tooltip("Button: start over.")]
    [SerializeField] private InputActionReference _restartAction;
    [Tooltip("Seconds after the screen appears before the restart button works, so a press meant for the game does not skip it.")]
    [SerializeField] private float _restartDelay = 1.5f;

    [Header("Text")]
    [SerializeField] private string _winTitle = "YOU WIN!";
    [SerializeField] private string _loseTitle = "YOU LOSE";
    [SerializeField] private string _winLine = "Every pizza delivered!";
    [Tooltip("{0} = pizzas boxed in the rack, {1} = pizzas ordered.")]
    [SerializeField] private string _missingLine = "Arrived with only {0} of {1} pizzas boxed";
    [SerializeField] private string _timeUpLine = "Too late! The customers gave up";
    [Tooltip("Delivery run: {0} = deliveries made, {1} = deliveries in the run.")]
    [SerializeField] private string _deliveredLine = "Delivered {0} of {1}";
    [SerializeField] private string _restartText = "Press Enter / Start to try again";
    [SerializeField] private int _titleSize = 96;
    [SerializeField] private int _lineSize = 36;
    [SerializeField] private int _restartSize = 28;

    [Header("Look")]
    [SerializeField] private Color _backColor = new Color(0.11f, 0.07f, 0.09f, 0.82f);
    [SerializeField] private Color _winColor = new Color(0.49f, 1f, 0.54f);
    [SerializeField] private Color _loseColor = new Color(1f, 0.42f, 0.36f);
    [SerializeField] private Color _textColor = new Color(1f, 0.95f, 0.86f);

    private VisualElement _panel;
    private Label _title;
    private Label _line;
    private Label _deliveredLabel;
    private float _delayLeft;
    private bool _shown;

    private void Awake()
    {
        if (_restartAction == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("EndScreen: the restart action or the panel settings are not assigned. Use the EndScreen prefab (Assets/Prefabs/EndScreen.prefab).", this);
            enabled = false;
        }
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        _panel = new VisualElement { pickingMode = PickingMode.Ignore };
        _panel.style.position = Position.Absolute;
        _panel.style.left = _panel.style.right = _panel.style.top = _panel.style.bottom = 0f;
        _panel.style.backgroundColor = _backColor;
        _panel.style.alignItems = Align.Center;
        _panel.style.justifyContent = Justify.Center;
        _panel.style.display = DisplayStyle.None;
        root.Add(_panel);

        _title = Text(_titleSize, _textColor);
        _line = Text(_lineSize, _textColor);
        _line.style.marginTop = _lineSize;
        _deliveredLabel = Text(_lineSize, _textColor);
        _deliveredLabel.style.marginTop = _lineSize / 2f;
        _deliveredLabel.style.display = DisplayStyle.None;
        Label restart = Text(_restartSize, _textColor);
        restart.text = _restartText;
        restart.style.marginTop = _lineSize * 2f;
        _panel.Add(_title);
        _panel.Add(_line);
        _panel.Add(_deliveredLabel);
        _panel.Add(restart);
    }

    private void OnDisable()
    {
        if (_shown) _restartAction.action.Disable();
    }

    /// <summary>
    /// Shows the screen for this outcome; <paramref name="boxed"/> of <paramref name="ordered"/> pizzas stood in the rack.
    /// A delivery run (story 008) also passes how many of its <paramref name="deliveries"/> were made; the screen then
    /// adds that count under the main line. Without <paramref name="deliveries"/> that line stays hidden.
    /// </summary>
    public void Show(RunOutcome outcome, int boxed, int ordered, int delivered = 0, int deliveries = 0)
    {
        _deliveredLabel.text = string.Format(_deliveredLine, delivered, deliveries);
        _deliveredLabel.style.display = deliveries > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        bool won = outcome == RunOutcome.Won;
        _title.text = won ? _winTitle : _loseTitle;
        _title.style.color = won ? _winColor : _loseColor;
        _line.text = outcome == RunOutcome.Won ? _winLine
            : outcome == RunOutcome.LostTimeUp ? _timeUpLine
            : string.Format(_missingLine, boxed, ordered);
        _panel.style.display = DisplayStyle.Flex;
        _delayLeft = _restartDelay;
        _shown = true;
        _restartAction.action.Enable();
    }

    private void Update()
    {
        if (!_shown) return;
        _delayLeft -= Time.unscaledDeltaTime;
        if (_delayLeft <= 0f && _restartAction.action.WasPressedThisFrame())
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    private static Label Text(int size, Color color)
    {
        Label label = new Label { pickingMode = PickingMode.Ignore };
        label.style.fontSize = size;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.color = color;
        return label;
    }
}
