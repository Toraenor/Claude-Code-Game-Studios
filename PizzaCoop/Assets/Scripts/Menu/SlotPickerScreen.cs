using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The slot picker (story 037, design/ux/alpha-player-flow.md section 2.2a), between the main menu's Play and the city
/// select: one card per save slot with its stars out of the tour's total and its furthest open shift, or "Empty - new
/// game". PLAY on a card picks that slot (<see cref="SavedProgress.UseSlot"/>, remembered in
/// <see cref="GameSettings.LastSlot"/>) and raises <see cref="Picked"/>; DELETE on a card with progress asks first
/// (CANCEL is the default) and removes only that slot's file. Up/down walk a card, left/right go to the next card; Back
/// closes the screen. The number of slots comes from <see cref="SaveSlotSettings"/>. Built in code with UI Toolkit;
/// navigation comes from <see cref="MenuInput"/>. Lives on the SlotPicker prefab, opened by <see cref="MainMenuScreen"/>.
/// </summary>
[RequireComponent(typeof(UIDocument))]
[RequireComponent(typeof(MenuInput))]
public class SlotPickerScreen : MonoBehaviour
{
    [Tooltip("The tour (Assets/Data/Tour/Tour.asset): the stars a slot can hold and its shifts.")]
    [SerializeField] private TourDefinition _tour;
    [Tooltip("How many slots (Assets/Data/SaveSlots.asset).")]
    [SerializeField] private SaveSlotSettings _slots;
    [SerializeField] private string _title = "PICK A SAVE";
    [Tooltip("{0} = the slot's number.")]
    [SerializeField] private string _slotName = "SLOT {0}";
    [Tooltip("{0} = stars held on the tour, {1} = every star of the tour.")]
    [SerializeField] private string _starsLine = "{0} / {1} stars";
    [SerializeField] private string _furthestTitle = "Furthest open shift:";
    [Tooltip("{0} = the city, {1} = the shift's number in the city, {2} = its name.")]
    [SerializeField] private string _furthestLine = "{0} - Shift {1}: {2}";
    [SerializeField] private string _emptyLine = "Empty — new game";
    [SerializeField] private string _play = "PLAY";
    [SerializeField] private string _delete = "DELETE";
    [Tooltip("{0} = the slot's number, {1} = its stars (\"4 stars\").")]
    [SerializeField] private string _deleteQuestion = "Delete slot {0}? Its {1} and records are lost. The other slots stay.";
    [SerializeField] private string _deleteCancel = "CANCEL";
    [SerializeField] private string _deleteYes = "DELETE";
    [SerializeField] private string _footer = "Arrows / D-pad: move   |   Enter / A: choose   |   Esc / B: back";
    [Tooltip("Width of a slot's card (1080p units).")]
    [SerializeField] private float _cardWidth = 520f;

    private MenuInput _input;
    private VisualElement _layer, _confirm;
    private UiNav _nav, _confirmNav;
    private UiItem[] _playItems;

    /// <summary>Raised when Back closes the screen.</summary>
    public event Action Closed;

    /// <summary>Raised when a slot was picked; <see cref="SavedProgress.Slot"/> is that slot.</summary>
    public event Action Picked;

    /// <summary>True while the screen is shown (the delete confirmation included).</summary>
    public bool IsOpen { get; private set; }

    /// <summary>True while the delete confirmation is shown.</summary>
    public bool Confirming => _confirm != null && _confirm.style.display == DisplayStyle.Flex;

    /// <summary>The number of slots offered.</summary>
    public int SlotCount => _slots.SlotCount;

    /// <summary>The menu of the cards (for tests).</summary>
    public UiNav Nav => _nav;

    private void Awake()
    {
        _input = GetComponent<MenuInput>();
        if (_tour == null || _slots == null)
        {
            Debug.LogError("SlotPickerScreen: the tour or the save-slot settings are not assigned. Use the SlotPicker prefab (Assets/Prefabs/SlotPicker.prefab).", this);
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
        _confirm = UiTheme.Layer(root, UiTheme.Scrim);
        _confirm.style.alignItems = Align.Center;
        _confirm.style.justifyContent = Justify.Center;
        _confirm.style.display = DisplayStyle.None;
    }

    /// <summary>Shows the cards, the focus on the slot used last on this PC.</summary>
    public void Open()
    {
        if (!enabled) return;
        if (_layer == null) Build();
        Fill(Mathf.Clamp(GameSettings.LastSlot, 1, SlotCount));
        _confirm.style.display = DisplayStyle.None;
        _layer.style.display = DisplayStyle.Flex;
        IsOpen = true;
        _input.Nav = _nav;
    }

    private void Hide()
    {
        _layer.style.display = DisplayStyle.None;
        _confirm.style.display = DisplayStyle.None;
        IsOpen = false;
        _input.Nav = null;
    }

    private void Close()
    {
        Hide();
        Closed?.Invoke();
    }

    private static string StarsText(int n) => n == 1 ? "1 star" : n + " stars";

    private void Fill(int focusSlot)
    {
        float S = UiTheme.Scale;
        _layer.Clear();
        _nav = new UiNav { Back = Close };
        _playItems = new UiItem[SlotCount];

        UiTheme.OutlinedText(_layer, _title, UiTheme.H1Size + 8, UiTheme.Accent, true, 4f, TextAnchor.MiddleCenter).style.marginBottom = 26f * S;

        VisualElement cards = new VisualElement { pickingMode = PickingMode.Ignore };
        cards.style.flexDirection = FlexDirection.Row;
        cards.style.justifyContent = Justify.Center;
        cards.style.alignItems = Align.Stretch;
        _layer.Add(cards);

        for (int slot = 1; slot <= SlotCount; slot++)
        {
            int n = slot;
            TourProgress progress = SavedProgress.Load(SavedProgress.FileOf(n));
            bool played = progress.Ids.Any();
            VisualElement face = UiTheme.MakePanel(cards, out VisualElement holder, _cardWidth, 28f, 8f, UiTheme.Panel);
            holder.style.marginLeft = holder.style.marginRight = 16f * S;
            face.style.alignItems = Align.Center;
            face.style.flexGrow = 1f;
            UiTheme.OutlinedText(face, string.Format(_slotName, n), UiTheme.H1Size, UiTheme.Accent, true, 3f, TextAnchor.MiddleCenter).style.marginBottom = 10f * S;

            // What the slot holds, at the same height on every card
            VisualElement info = new VisualElement { pickingMode = PickingMode.Ignore };
            info.style.alignItems = Align.Center;
            info.style.justifyContent = Justify.Center;
            info.style.minHeight = 150f * S;
            info.style.marginBottom = 14f * S;
            face.Add(info);
            if (played)
            {
                VisualElement stars = new VisualElement { pickingMode = PickingMode.Ignore };
                stars.style.flexDirection = FlexDirection.Row;
                stars.style.alignItems = Align.Center;
                stars.style.marginBottom = 10f * S;
                UiParts.Star(stars, 44f, true).style.marginRight = 10f * S;
                UiTheme.Text(stars, string.Format(_starsLine, _tour.StarsHeld(progress), _tour.StarsAvailable), UiTheme.BodySize, UiTheme.Ink, true);
                info.Add(stars);
                ShiftDefinition furthest = _tour.AllShifts.LastOrDefault(s => TourRules.ShiftOpen(_tour, progress, s));
                if (furthest != null && _tour.Locate(furthest, out CityDefinition city, out int index))
                {
                    UiTheme.Text(info, _furthestTitle, UiTheme.SmallSize, UiTheme.DisabledText, false, TextAnchor.MiddleCenter);
                    Label where = UiTheme.Text(info, string.Format(_furthestLine, city.displayName, index + 1, furthest.displayName), UiTheme.SmallSize, UiTheme.Ink, true, TextAnchor.MiddleCenter);
                    where.style.whiteSpace = WhiteSpace.Normal;
                }
            }
            else UiTheme.Text(info, _emptyLine, UiTheme.BodySize, UiTheme.Ink, false, TextAnchor.MiddleCenter);

            UiItem play = _nav.AddButton(face, _play, () => Pick(n), true, _cardWidth - 90f);
            play.Column = n - 1;
            _playItems[n - 1] = play;
            if (played)
            {
                UiItem delete = _nav.AddButton(face, _delete, () => AskDelete(n), false, _cardWidth - 90f, 72f, UiTheme.BodySize - 4);
                delete.Column = n - 1;
            }
        }

        UiTheme.OutlinedText(_layer, _footer, UiTheme.SmallSize, UiTheme.TextInverse, false, 2f, TextAnchor.MiddleCenter).style.marginTop = 24f * S;
        _nav.SetIndex(_nav.Items.ToList().IndexOf(_playItems[focusSlot - 1]), false);
    }

    private void Pick(int slot)
    {
        if (slot != SavedProgress.Slot) ShiftChoice.Picked = null;   // the city select's focus belongs to the other slot
        GameSettings.LastSlot = slot;
        SavedProgress.UseSlot(slot);
        Hide();
        Picked?.Invoke();
    }

    /// <summary>Asks whether to delete a slot; CANCEL is focused. Shown by the DELETE button of a card with progress.</summary>
    public void AskDelete(int slot)
    {
        if (!IsOpen) return;
        int stars = _tour.StarsHeld(SavedProgress.Load(SavedProgress.FileOf(slot)));
        _confirm.Clear();
        _confirmNav = new UiNav();
        VisualElement face = UiTheme.MakePanel(_confirm, out VisualElement holder, 860f);
        face.style.alignItems = Align.Center;
        Label question = UiTheme.Text(face, string.Format(_deleteQuestion, slot, StarsText(stars)), UiTheme.BodySize + 4, UiTheme.Ink, true, TextAnchor.MiddleCenter);
        question.style.whiteSpace = WhiteSpace.Normal;
        question.style.marginBottom = 28f * UiTheme.Scale;
        _confirmNav.AddButton(face, _deleteCancel, () => CloseConfirm(slot), true, 420f);
        _confirmNav.AddButton(face, _deleteYes, () =>
        {
            SavedProgress.Delete(slot);
            Fill(slot);
            CloseConfirm(slot);
        }, false, 420f).Label.name = "confirm-yes";
        _confirmNav.Back = () => CloseConfirm(slot);
        _confirmNav.FocusFirst();
        _layer.style.display = DisplayStyle.None;
        _confirm.style.display = DisplayStyle.Flex;
        _input.Nav = _confirmNav;
    }

    private void CloseConfirm(int slot)
    {
        _confirm.style.display = DisplayStyle.None;
        _layer.style.display = DisplayStyle.Flex;
        _nav.SetIndex(_nav.Items.ToList().IndexOf(_playItems[slot - 1]), false);
        _input.Nav = _nav;
    }
}
