using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// The city select (story 019, design/ux/alpha-player-flow.md section 2.2b), between the main menu's Play and the lobby:
/// one card per city of the tour with its name, its pizza, its shifts and the stars earned in each. A locked city or
/// shift shows a lock and, in words, what opens it. Up/down walk a card's shifts, left/right go to the next card
/// (<see cref="UiNav.Sideways"/>); a shift loads the game scene with it (<see cref="ShiftChoice.Picked"/>); Back closes the
/// screen and the main menu shows again. Built in code with UI Toolkit; navigation comes from <see cref="MenuInput"/>.
/// Lives on the CitySelect prefab, opened by <see cref="MainMenuScreen"/>.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(MenuInput))]
public class CitySelectScreen : MonoBehaviour
{
    [Tooltip("The tour (Assets/Data/Tour/Tour.asset).")]
    [SerializeField] private TourDefinition _tour;
    [Tooltip("Name of the scene that opens on the join screen.")]
    [SerializeField] private string _gameScene = "Game";
    [SerializeField] private string _title = "PICK A SHIFT";
    [Tooltip("{0} = stars held on the tour, {1} = every star of the tour.")]
    [SerializeField] private string _starsLine = "{0} / {1} stars";
    [Tooltip("{0} = the city's pizza.")]
    [SerializeField] private string _pizzaLine = "Pizza of the city: {0}";
    [Tooltip("{0} = the shift's number in the city, {1} = its name.")]
    [SerializeField] private string _shiftLabel = "{0}. {1}";
    [Tooltip("Under a locked shift. {0} = the stars needed (\"1 star\"), {1} = the name of the shift before.")]
    [SerializeField] private string _lockedShift = "Get {0} in {1} to open";
    [Tooltip("On a locked city. {0} = the stars it needs (\"9 stars\"), {1} = the stars held.")]
    [SerializeField] private string _lockedCity = "Collect {0} on the tour to open  -  you have {1}";
    [SerializeField] private string _footer = "Arrows / D-pad: move   |   Enter / A: play   |   Esc / B: back";
    [Tooltip("Width of a city's card (1080p units).")]
    [SerializeField] private float _cardWidth = 700f;

    private MenuInput _input;
    private VisualElement _layer;
    private UiNav _nav;

    /// <summary>Raised when Back closes the screen.</summary>
    public event Action Closed;

    /// <summary>True while the screen is shown.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The tour shown.</summary>
    public TourDefinition Tour => _tour;

    /// <summary>The menu of the shifts (for tests).</summary>
    public UiNav Nav => _nav;

    private void Awake()
    {
        _input = GetComponent<MenuInput>();
        if (_tour == null)
        {
            Debug.LogError("CitySelectScreen: the tour is not assigned. Use the CitySelect prefab (Assets/Prefabs/CitySelect.prefab).", this);
            enabled = false;
        }
    }

    private void Start()
    {
        if (_layer == null) Build();
    }

    private void Build()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;
        _layer = UiTheme.Layer(root, UiTheme.Scrim);
        _layer.style.alignItems = Align.Center;
        _layer.style.justifyContent = Justify.Center;
        _layer.style.display = DisplayStyle.None;
    }

    /// <summary>Shows the cards with the saved stars, the focus on the shift to play next.</summary>
    public void Open()
    {
        if (!enabled) return;
        if (_layer == null) Build();
        Fill(SavedProgress.Current);
        _layer.style.display = DisplayStyle.Flex;
        IsOpen = true;
        _input.Nav = _nav;
    }

    private void Close()
    {
        _layer.style.display = DisplayStyle.None;
        IsOpen = false;
        _input.Nav = null;
        Closed?.Invoke();
    }

    private static string StarsText(int n) => n == 1 ? "1 star" : n + " stars";

    private void Fill(TourProgress progress)
    {
        float S = UiTheme.Scale;
        _layer.Clear();
        _nav = new UiNav { Back = Close };

        VisualElement title = UiTheme.OutlinedText(_layer, _title, UiTheme.H1Size + 8, UiTheme.Accent, true, 4f, TextAnchor.MiddleCenter);
        VisualElement total = new VisualElement { pickingMode = PickingMode.Ignore };
        total.style.flexDirection = FlexDirection.Row;
        total.style.alignItems = Align.Center;
        total.style.marginTop = 6f * S; total.style.marginBottom = 22f * S;
        UiParts.Star(total, 44f, true).style.marginRight = 10f * S;
        UiTheme.OutlinedText(total, string.Format(_starsLine, _tour.StarsHeld(progress), _tour.StarsAvailable), UiTheme.BodySize, UiTheme.TextInverse, true, 2f);
        _layer.Add(total);

        VisualElement cards = new VisualElement { pickingMode = PickingMode.Ignore };
        cards.style.flexDirection = FlexDirection.Row;
        cards.style.justifyContent = Justify.Center;
        cards.style.alignItems = Align.FlexStart;
        _layer.Add(cards);

        int focus = -1, fallback = -1;
        for (int c = 0; c < _tour.cities.Length; c++)
        {
            CityDefinition city = _tour.cities[c];
            if (city == null) continue;
            bool cityOpen = TourRules.CityOpen(_tour, progress, city);
            VisualElement face = UiTheme.MakePanel(cards, out VisualElement holder, _cardWidth, 28f, 8f, cityOpen ? UiTheme.Panel : UiTheme.DisabledFill);
            holder.style.marginLeft = holder.style.marginRight = 16f * S;
            face.style.alignItems = Align.Center;
            UiTheme.OutlinedText(face, city.displayName.ToUpperInvariant(), UiTheme.H1Size, cityOpen ? UiTheme.Accent : UiTheme.DisabledText, true, 3f, TextAnchor.MiddleCenter);
            UiTheme.Text(face, string.Format(_pizzaLine, city.pizzaName), UiTheme.BodySize - 4, UiTheme.Ink, false, TextAnchor.MiddleCenter).style.marginBottom = 16f * S;
            if (!cityOpen) LockLine(face, string.Format(_lockedCity, StarsText(city.starsToOpen), _tour.StarsHeld(progress)), 20f);

            for (int i = 0; i < city.shifts.Length; i++)
            {
                ShiftDefinition shift = city.shifts[i];
                if (shift == null) continue;
                bool open = TourRules.ShiftOpen(_tour, progress, city, i);
                UiItem item = _nav.AddButton(face, string.Format(_shiftLabel, i + 1, shift.displayName), () => Pick(shift), false, _cardWidth - 90f, 84f, UiTheme.BodySize);
                item.Column = c;
                item.Label.style.unityTextAlign = TextAnchor.MiddleLeft;
                VisualElement marks = new VisualElement { pickingMode = PickingMode.Ignore };
                marks.style.flexDirection = FlexDirection.Row;
                marks.style.alignItems = Align.Center;
                item.Face.Add(marks);
                if (open)
                {
                    int stars = progress.StarsOf(shift.id);
                    for (int k = 0; k < shift.StarCount; k++) UiParts.Star(marks, 40f, k < stars).style.marginLeft = 4f * S;
                    int index = _nav.Items.Count - 1;
                    if (fallback < 0) fallback = index;
                    if (shift == ShiftChoice.Picked || (focus < 0 && stars == 0)) focus = index;
                }
                else
                {
                    UiParts.Lock(marks, 44f);
                    item.SetEnabled(false);
                    if (cityOpen && i > 0 && city.shifts[i - 1] != null)
                    {
                        item.Holder.style.marginBottom = 4f * S;
                        LockLine(face, string.Format(_lockedShift, StarsText(_tour.starsToOpenNextShift), city.shifts[i - 1].displayName), 16f);
                    }
                }
            }
        }

        VisualElement foot = UiTheme.OutlinedText(_layer, _footer, UiTheme.SmallSize, UiTheme.TextInverse, false, 2f, TextAnchor.MiddleCenter);
        foot.style.marginTop = 24f * S;
        if (focus < 0) focus = fallback;
        if (focus >= 0) _nav.SetIndex(focus, false);
    }

    // A lock and what opens it, in words
    private static void LockLine(VisualElement parent, string text, float marginBottom)
    {
        VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginBottom = marginBottom * UiTheme.Scale;
        UiParts.Lock(row, 32f).style.marginRight = 8f * UiTheme.Scale;
        UiTheme.Text(row, text, UiTheme.SmallSize, UiTheme.Ink, false);
        parent.Add(row);
    }

    private void Pick(ShiftDefinition shift)
    {
        ShiftChoice.Picked = shift;
        SceneManager.LoadScene(_gameScene);
    }
}
