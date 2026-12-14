using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// The pause menu (design/ux/alpha-player-flow.md section 4): Esc or Start during the countdown or the run freezes
/// time and opens Resume / Restart / Settings / Quit to Menu; Restart and Quit ask first, defaulting to Cancel. Any device
/// can navigate it. Lives on the PauseMenu prefab; the GameRun is a scene link.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(MenuInput))]
public class PauseMenu : MonoBehaviour
{
    [Header("Input (Menu map of Assets/Input/PizzaRushControls)")]
    [SerializeField] private InputActionReference _pauseAction;
    [Header("Scene links")]
    [Tooltip("Scene link: tells whether pausing is allowed (countdown or run).")]
    [SerializeField] private GameRun _run;
    [Tooltip("Name of the main-menu scene.")]
    [SerializeField] private string _menuScene = "MainMenu";

    private MenuInput _input;
    private VisualElement _pause, _settings, _confirm;
    private UiNav _pauseNav, _settingsNav, _confirmNav;
    private Label _confirmText;
    private System.Action _confirmYes;
    private float _savedScale = 1f;
    private bool _open;
    private int _closedFrame = -1;   // the Esc that closes the menu must not reopen it in the same frame

    /// <summary>True while the menu is open.</summary>
    public bool IsOpen => _open;

    private void Awake()
    {
        _input = GetComponent<MenuInput>();
        if (_pauseAction == null || _run == null)
        {
            Debug.LogError("PauseMenu: the pause action or the GameRun link is not assigned. Use the PauseMenu prefab and link the GameRun in the scene.", this);
            enabled = false;
        }
    }

    private void OnEnable() { if (_pauseAction != null) _pauseAction.action.Enable(); }
    private void OnDisable()
    {
        if (_pauseAction != null) _pauseAction.action.Disable();
        if (_open) Close(false);
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;

        _pause = UiTheme.Layer(root, UiTheme.Scrim);
        _pause.style.alignItems = Align.Center;
        _pause.style.justifyContent = Justify.Center;
        _pauseNav = new UiNav();
        VisualElement face = UiTheme.MakePanel(_pause, out VisualElement holder, 640f);
        face.style.alignItems = Align.Center;
        VisualElement title = UiTheme.OutlinedText(face, "PAUSED", UiTheme.H1Size + 10, UiTheme.Accent, true, 4f, TextAnchor.MiddleCenter);
        title.style.marginBottom = 28f * UiTheme.Scale;
        _pauseNav.AddButton(face, "RESUME", () => Close(true), true);
        _pauseNav.AddButton(face, "RESTART", () => Ask("Restart the run? Progress is lost.", "RESTART", Restart));
        _pauseNav.AddButton(face, "SETTINGS", () => Switch(_settings, _settingsNav));
        _pauseNav.AddButton(face, "QUIT TO MENU", () => Ask("Quit to menu? This run will be lost.", "QUIT", QuitToMenu));
        _pauseNav.Back = () => Close(true);
        _pauseNav.FocusFirst();

        _settings = UiTheme.Layer(root, UiTheme.Scrim);
        _settings.style.alignItems = Align.Center;
        _settings.style.justifyContent = Justify.Center;
        _settingsNav = new UiNav();
        SettingsPanel.Build(_settings, _settingsNav, () => Switch(_pause, _pauseNav));

        _confirm = UiTheme.Layer(root, UiTheme.Scrim);
        _confirm.style.alignItems = Align.Center;
        _confirm.style.justifyContent = Justify.Center;
        _confirmNav = new UiNav();
        VisualElement cface = UiTheme.MakePanel(_confirm, out VisualElement cholder, 760f);
        cface.style.alignItems = Align.Center;
        _confirmText = UiTheme.Text(cface, "", UiTheme.BodySize + 4, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        _confirmText.style.marginBottom = 28f * UiTheme.Scale;
        _confirmNav.AddButton(cface, "CANCEL", () => Switch(_pause, _pauseNav), true, 420f);
        UiItem yes = _confirmNav.AddButton(cface, "OK", () => _confirmYes?.Invoke(), false, 420f);
        yes.Label.name = "confirm-yes";
        _confirmNav.Back = () => Switch(_pause, _pauseNav);
        _confirmNav.FocusFirst();

        Hide();
    }

    private void Hide()
    {
        foreach (VisualElement l in new[] { _pause, _settings, _confirm }) l.style.display = DisplayStyle.None;
        _input.Nav = null;
    }

    private void Switch(VisualElement layer, UiNav nav)
    {
        foreach (VisualElement l in new[] { _pause, _settings, _confirm }) l.style.display = l == layer ? DisplayStyle.Flex : DisplayStyle.None;
        _input.Nav = nav;
    }

    private void Ask(string question, string yesLabel, System.Action yes)
    {
        _confirmText.text = question;
        _confirmNav.Items[1].Text = yesLabel;
        _confirmYes = yes;
        _confirmNav.SetIndex(0, false);
        Switch(_confirm, _confirmNav);
    }

    // Run-and-observe hook (ScreenshotOnArg --ui <name>)
    private void DebugShow(string screen)
    {
        if (screen != "pause" && screen != "settings" && screen != "confirm") return;
        if (!_open) Open();
        if (screen == "settings") Switch(_settings, _settingsNav);
        else if (screen == "confirm") Ask("Restart the run? Progress is lost.", "RESTART", Restart);
    }

    private void Update()
    {
        if (_open || !_run.CanPause || _closedFrame == Time.frameCount) return;
        if (_pauseAction.action.WasPressedThisFrame()) Open();
    }

    private void Open()
    {
        _open = true;
        HitStop.Cancel();   // a running hit-stop would give the time scale back
        _savedScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        _run.SetGameInputPaused(true);
        AudioDirector.Play(Sfx.Pause);
        _pauseNav.SetIndex(0, false);
        Switch(_pause, _pauseNav);
    }

    private void Close(bool sound)
    {
        if (!_open) return;
        _open = false;
        _closedFrame = Time.frameCount;
        Time.timeScale = _savedScale;
        AudioListener.pause = false;
        _run.SetGameInputPaused(false);
        if (sound) AudioDirector.Play(Sfx.UiBack);
        Hide();
    }

    private void Restart()
    {
        Close(false);
        SeatMemory.RequestRetry();
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    private void QuitToMenu()
    {
        Close(false);
        SeatMemory.Clear();
        SceneManager.LoadScene(_menuScene);
    }
}
