using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// The main menu (design/ux/alpha-player-flow.md sections 2.2-2.4 and 5): title lockup, Play / How to Play / Settings /
/// Quit, the three How to Play cards (shown automatically the first time Play is chosen) and the settings screen.
/// Play opens the slot picker (story 037), then How to Play when that slot has not seen it, then the city select
/// (story 019); each is its own prefab in the scene, and a shift loads the game scene on the join screen. Back on the
/// city select returns to the slot picker. Progress is deleted per slot on the slot picker. Built in code with UI
/// Toolkit; navigation comes from
/// <see cref="MenuInput"/>. Lives on the MainMenu prefab.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(MenuInput))]
public class MainMenuScreen : MonoBehaviour
{
    [Tooltip("Name of the scene that opens on the join screen.")]
    [SerializeField] private string _gameScene = "Game";
    [SerializeField] private string _title1 = "PIZZA";
    [SerializeField] private string _title2 = "RUSH";
    [SerializeField] private string _tagline = "Drive. Cook. Deliver.";
    [Tooltip("Scene link: the city select opened by Play (Assets/Prefabs/CitySelect.prefab).")]
    [SerializeField] private CitySelectScreen _citySelect;
    [Tooltip("Scene link: the slot picker opened by Play (Assets/Prefabs/SlotPicker.prefab).")]
    [SerializeField] private SlotPickerScreen _slotPicker;

    private MenuInput _input;
    private VisualElement _main, _how, _settings;
    private VisualElement _newBadge;
    private UiNav _mainNav, _howNav, _settingsNav;
    private int _card;
    private bool _firstRun;
    private VisualElement _cardFace;
    private UiItem _next;
    private VisualElement[] _dots;

    private static readonly string[] CardTitles = { "Two seats, one truck", "Driver: serve the customers", "Cook: bake and box" };
    private static readonly string[][] CardLines =
    {
        new[] { "The Driver steers the truck. The Cook works in the back.", "Serve them fast for more points. Points earn the stars!" },
        new[] { "Follow an arrow to a customer's beacon, slow down inside the circle.", "A bright arrow: their pizza is in the rack. Bumps throw the kitchen about!" },
        new[] { "Dough, sauce, toppings, oven, then box it into the rack.", "Burned or dropped pizzas are lost. Shout when it gets wild." },
    };

    private void Awake() => _input = GetComponent<MenuInput>();

    private void Start()
    {
        GameSettings.ApplyAll();
        Time.timeScale = 1f;
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;
        BuildMain(root);
        BuildHow(root);
        BuildSettings(root);
        Show(_main, _mainNav);
        GameSettings.Changed += OnSettingsChanged;
        if (_citySelect != null) _citySelect.Closed += OnCitiesClosed;
        else Debug.LogError("MainMenuScreen: the city select is not linked. Build the menu scene with PizzaRush/Build Alpha; Play loads the first shift meanwhile.", this);
        if (_slotPicker != null) { _slotPicker.Closed += OnSlotsClosed; _slotPicker.Picked += OnSlotPicked; }
        else Debug.LogError("MainMenuScreen: the slot picker is not linked. Build the menu scene with PizzaRush/Build Alpha; Play uses the last slot meanwhile.", this);
        // The end screen's way back to the city select
        if (ShiftChoice.OpenCitySelect)
        {
            ShiftChoice.OpenCitySelect = false;
            OpenCities();
        }
    }

    private void OnDestroy()
    {
        GameSettings.Changed -= OnSettingsChanged;
        if (_citySelect != null) _citySelect.Closed -= OnCitiesClosed;
        if (_slotPicker != null) { _slotPicker.Closed -= OnSlotsClosed; _slotPicker.Picked -= OnSlotPicked; }
    }

    // Back on the city select: one step back, to the slot picker
    private void OnCitiesClosed()
    {
        if (_slotPicker != null && _slotPicker.isActiveAndEnabled) OpenSlots();
        else Show(_main, _mainNav);
    }

    private void OnSlotsClosed() => Show(_main, _mainNav);

    // Play: the slot picker, whose slot leads on to the city select
    private void OpenSlots()
    {
        if (_slotPicker == null || !_slotPicker.isActiveAndEnabled) { OnSlotPicked(); return; }   // never an empty screen
        HideAll();
        _slotPicker.Open();
    }

    // A slot was picked: its first visit shows How to Play first (story 037: seen per slot)
    private void OnSlotPicked()
    {
        if (!SavedProgress.Current.SeenHowTo) OpenHow(true);
        else OpenCities();
    }

    private void HideAll()
    {
        foreach (VisualElement l in new[] { _main, _how, _settings }) l.style.display = DisplayStyle.None;
        _input.Nav = null;
    }

    // Play: the city select, whose shift loads the game
    private void OpenCities()
    {
        if (_citySelect == null || !_citySelect.isActiveAndEnabled) { LoadGame(); return; }   // never an empty screen
        HideAll();
        _citySelect.Open();
    }

    // Run-and-observe hook (ScreenshotOnArg --ui <name>): opens a screen so it can be photographed
    private void DebugShow(string screen)
    {
        if (screen == "how") OpenHow(false);
        else if (screen == "how2") { OpenHow(false); SetCard(1); }
        else if (screen == "how3") { OpenHow(false); SetCard(2); }
        else if (screen == "settings") Show(_settings, _settingsNav);
        else if (screen == "cities") OpenCities();
        else if (screen == "slots") OpenSlots();
        else if (screen == "slot-delete")
        {
            // The delete confirmation of the first slot with progress
            OpenSlots();
            for (int n = 1; _slotPicker != null && n <= _slotPicker.SlotCount; n++)
                if (SavedProgress.Load(SavedProgress.FileOf(n)).Ids.Any()) { _slotPicker.AskDelete(n); break; }
        }
    }

    private void OnSettingsChanged()
    {
        // Reduce effects changes the focus look; refresh the visible rows
        foreach (UiNav nav in new[] { _mainNav, _howNav, _settingsNav })
            if (nav != null) foreach (UiItem item in nav.Items) item.Refresh();
    }

    private void Show(VisualElement layer, UiNav nav)
    {
        foreach (VisualElement l in new[] { _main, _how, _settings }) l.style.display = l == layer ? DisplayStyle.Flex : DisplayStyle.None;
        // The slot used last may have changed (picked, deleted) since the badge was made
        if (layer == _main && _newBadge != null) _newBadge.style.display = SavedProgress.Current.SeenHowTo ? DisplayStyle.None : DisplayStyle.Flex;
        _input.Nav = nav;
        if (!GameSettings.ReduceEffects) PopIn(layer);
    }

    private void PopIn(VisualElement layer)
    {
        layer.style.opacity = 0f;
        float start = Time.unscaledTime;
        layer.schedule.Execute(() =>
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.25f);
            layer.style.opacity = Mathf.Clamp01(t * 3f);
        }).Every(16).Until(() => Time.unscaledTime - start > 0.3f);
    }

    // ---- Main ----
    private void BuildMain(VisualElement root)
    {
        _main = UiTheme.Layer(root);
        VisualElement band = UiTheme.Layer(_main, new Color(0.118f, 0.102f, 0.169f, 0.28f));
        band.style.right = new Length(52f, LengthUnit.Percent);

        VisualElement column = new VisualElement { pickingMode = PickingMode.Ignore };
        column.style.position = Position.Absolute;
        column.style.left = 96f * UiTheme.Scale; column.style.top = 60f * UiTheme.Scale; column.style.bottom = 60f * UiTheme.Scale;
        _main.Add(column);

        VisualElement t1 = UiTheme.OutlinedText(column, _title1, UiTheme.TitleSize, UiTheme.Accent, true, 5f);
        VisualElement t2 = UiTheme.OutlinedText(column, _title2, Mathf.RoundToInt(UiTheme.TitleSize * 1.15f), UiTheme.Accent, true, 5f);
        t2.style.rotate = new Rotate(new Angle(-3f, AngleUnit.Degree));
        t2.style.marginTop = -26f * UiTheme.Scale;
        t2.style.marginLeft = 24f * UiTheme.Scale;
        VisualElement tag = UiTheme.OutlinedText(column, _tagline, UiTheme.BodySize, UiTheme.TextInverse, true, 2f);
        tag.style.marginTop = 6f * UiTheme.Scale;
        tag.style.marginBottom = 40f * UiTheme.Scale;

        _mainNav = new UiNav();
        _mainNav.AddButton(column, "PLAY", OnPlay, true);
        UiItem how = _mainNav.AddButton(column, "HOW TO PLAY", () => OpenHow(false));
        _mainNav.AddButton(column, "SETTINGS", () => Show(_settings, _settingsNav));
        if (Application.platform != RuntimePlatform.WebGLPlayer && !Application.isConsolePlatform)
            _mainNav.AddButton(column, "QUIT", OnQuit);
        _mainNav.FocusFirst();
        // Shown while the slot used last on this PC has not seen the how-to; refreshed each time the main menu shows
        _newBadge = UiParts.Pill(how.Holder, "NEW!", UiTheme.Success, UiTheme.Ink, 20);
        _newBadge.style.position = Position.Absolute;
        _newBadge.style.right = 24f * UiTheme.Scale; _newBadge.style.top = -16f * UiTheme.Scale;
        _newBadge.style.rotate = new Rotate(new Angle(6f, AngleUnit.Degree));
        _newBadge.style.display = SavedProgress.Current.SeenHowTo ? DisplayStyle.None : DisplayStyle.Flex;

        VisualElement foot = UiTheme.OutlinedText(_main, "v" + Application.version + " alpha   |   Arrows / D-pad: move   |   Enter / A: choose", UiTheme.SmallSize, UiTheme.TextInverse, false, 2f);
        foot.style.position = Position.Absolute;
        foot.style.left = 96f * UiTheme.Scale; foot.style.bottom = 24f * UiTheme.Scale;
    }

    private void OnPlay() => OpenSlots();

    private void LoadGame() => SceneManager.LoadScene(_gameScene);

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- How to play ----
    private void BuildHow(VisualElement root)
    {
        _how = UiTheme.Layer(root, UiTheme.Scrim);
        _how.style.alignItems = Align.Center;
        _how.style.justifyContent = Justify.Center;
        _howNav = new UiNav();
        VisualElement face = UiTheme.MakePanel(_how, out VisualElement holder, 1000f);
        face.style.alignItems = Align.Center;
        _cardFace = new VisualElement { pickingMode = PickingMode.Ignore };
        _cardFace.style.alignItems = Align.Center;
        _cardFace.style.minHeight = 400f * UiTheme.Scale;
        face.Add(_cardFace);
        VisualElement dots = new VisualElement { pickingMode = PickingMode.Ignore };
        dots.style.flexDirection = FlexDirection.Row;
        dots.style.marginTop = 8f * UiTheme.Scale; dots.style.marginBottom = 20f * UiTheme.Scale;
        _dots = new VisualElement[CardTitles.Length];
        for (int i = 0; i < _dots.Length; i++)
        {
            _dots[i] = UiParts.Circle(dots, 22f * UiTheme.Scale, UiTheme.PanelAlt, 3f);
            _dots[i].style.marginLeft = _dots[i].style.marginRight = 8f * UiTheme.Scale;
        }
        face.Add(dots);
        _next = _howNav.AddButton(face, "NEXT", AdvanceCard, true, 420f);
        _next.Adjust = dir => SetCard(_card + dir);
        UiItem prev = _howNav.AddButton(face, "PREVIOUS", () => SetCard(_card - 1), false, 420f);
        prev.Adjust = dir => SetCard(_card + dir);
        _howNav.Back = CloseHow;
        _howNav.FocusFirst();
        SetCard(0);
    }

    private void OpenHow(bool firstRun)
    {
        _firstRun = firstRun;
        SetCard(0);
        _howNav.FocusFirst();
        _howNav.SetIndex(0, false);
        Show(_how, _howNav);
    }

    private void AdvanceCard()
    {
        if (_card < CardTitles.Length - 1) SetCard(_card + 1);
        else FinishHow();
    }

    private void FinishHow()
    {
        if (_firstRun) { MarkHowToSeen(); OpenCities(); }
        else CloseHow();
    }

    private void CloseHow()
    {
        if (_firstRun) MarkHowToSeen();
        Show(_main, _mainNav);
    }

    // Only the first-run showing marks the picked slot: How to Play from the main menu has no slot picked yet
    private static void MarkHowToSeen()
    {
        SavedProgress.Current.SeenHowTo = true;
        SavedProgress.Save();
    }

    private void SetCard(int index)
    {
        _card = Mathf.Clamp(index, 0, CardTitles.Length - 1);
        _cardFace.Clear();
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.height = 190f * UiTheme.Scale;
        art.style.flexDirection = FlexDirection.Row;
        art.style.alignItems = Align.Center;
        art.style.justifyContent = Justify.Center;
        art.style.marginBottom = 12f * UiTheme.Scale;
        BuildArt(art, _card);
        _cardFace.Add(art);
        VisualElement title = UiTheme.OutlinedText(_cardFace, CardTitles[_card], UiTheme.H1Size - 6, UiTheme.Accent, true, 3f, TextAnchor.MiddleCenter);
        title.style.marginBottom = 12f * UiTheme.Scale;
        foreach (string line in CardLines[_card])
        {
            Label l = UiTheme.Text(_cardFace, line, UiTheme.BodySize - 2, UiTheme.Ink, false, TextAnchor.MiddleCenter);
            l.style.marginBottom = 8f * UiTheme.Scale;
        }
        for (int i = 0; i < _dots.Length; i++) _dots[i].style.backgroundColor = i == _card ? UiTheme.Accent : UiTheme.PanelAlt;
        _next.Text = _card == CardTitles.Length - 1 ? "DONE" : "NEXT";
    }

    private static void BuildArt(VisualElement art, int card)
    {
        if (card == 0)
        {
            foreach (string role in new[] { "COOK", "DRIVER" })
            {
                VisualElement face = UiTheme.MakePanel(art, out VisualElement holder, 250f, 36f, 6f, role == "COOK" ? UiTheme.Panel : UiTheme.Accent);
                holder.style.marginLeft = holder.style.marginRight = 18f * UiTheme.Scale;
                face.style.alignItems = Align.Center;
                UiTheme.Text(face, role, UiTheme.H1Size - 14, role == "COOK" ? UiTheme.Ink : UiTheme.TextInverse, true, TextAnchor.MiddleCenter);
                UiTheme.Text(face, role == "COOK" ? "WASD + E" : "Arrows", UiTheme.SmallSize, role == "COOK" ? UiTheme.Ink : UiTheme.TextInverse, false, TextAnchor.MiddleCenter);
            }
        }
        else if (card == 1)
        {
            VisualElement beacon = UiParts.Circle(art, 150f * UiTheme.Scale, UiTheme.Beacon, 4f);
            beacon.style.marginRight = 28f * UiTheme.Scale;
            beacon.style.alignItems = Align.Center; beacon.style.justifyContent = Justify.Center;
            UiTheme.OutlinedText(beacon, "SLOW", UiTheme.BodySize, UiTheme.TextInverse, true, 2f, TextAnchor.MiddleCenter);
            UiTheme.OutlinedText(art, ">>>", 90, UiTheme.Success, true, 4f, TextAnchor.MiddleCenter);
        }
        else
        {
            UiParts.Pizza(art, 210f);
            VisualElement arrow = UiParts.Arrow(art, 120f, 64f);
            arrow.style.marginLeft = arrow.style.marginRight = 22f * UiTheme.Scale;
            UiParts.Box(art, 150f);
        }
    }

    // ---- Settings ----
    private void BuildSettings(VisualElement root)
    {
        _settings = UiTheme.Layer(root, UiTheme.Scrim);
        _settings.style.alignItems = Align.Center;
        _settings.style.justifyContent = Justify.Center;
        _settingsNav = new UiNav();
        SettingsPanel.Build(_settings, _settingsNav, () => Show(_main, _mainNav));
    }
}
