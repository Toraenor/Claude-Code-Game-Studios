using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// One focusable row of a menu: a button, a slider, a toggle or a choice. Built by <see cref="UiNav"/>. Its look follows
/// the alpha UI style: ink outline, hard shadow, focus = nav-blue ring + chevron pointer + scale + longer shadow
/// (so focus never relies on colour alone).
/// </summary>
public class UiItem
{
    /// <summary>What the row does.</summary>
    public enum Kind { Button, Slider, Toggle, Choice }

    public readonly Kind Type;
    public readonly VisualElement Holder;
    public Action Activate;
    public Action<int> Adjust;
    public bool Enabled = true;
    /// <summary>The column of a grid of cards the row sits in (0 for a plain list). Up/down stay in it; left/right cross columns.</summary>
    public int Column;

    internal VisualElement Face, Shadow, Ring, Pointer, Fill;
    internal Label Label, Value;
    private bool _focused, _pressed;
    private readonly bool _primary;
    private readonly float _height;

    internal UiItem(Kind type, VisualElement holder, VisualElement face, VisualElement shadow, VisualElement ring, VisualElement pointer, Label label, Label value, bool primary, float height)
    {
        Type = type; Holder = holder; Face = face; Shadow = shadow; Ring = ring; Pointer = pointer; Label = label; Value = value; _primary = primary; _height = height;
    }

    /// <summary>The text of the label.</summary>
    public string Text { get => Label.text; set => Label.text = value; }

    /// <summary>The value text shown on the right of a slider, toggle or choice row (empty for a button).</summary>
    public string ValueText => Value != null ? Value.text : "";

    /// <summary>Shows the current value text on the right of the row.</summary>
    public void SetValue(string text) { if (Value != null) Value.text = text; }

    /// <summary>Sets a slider's fill (0..1).</summary>
    public void SetFill(float t) { if (Fill != null) Fill.style.width = new Length(Mathf.Clamp01(t) * 100f, LengthUnit.Percent); }

    /// <summary>Enables or greys out the row.</summary>
    public void SetEnabled(bool enabled)
    {
        Enabled = enabled;
        Refresh();
    }

    /// <summary>Applies the focus look.</summary>
    public void SetFocused(bool focused)
    {
        _focused = focused;
        Refresh();
    }

    /// <summary>Shows a pressed state for a moment.</summary>
    public void Press()
    {
        _pressed = true;
        Refresh();
        Holder.schedule.Execute(() => { _pressed = false; Refresh(); }).StartingIn(90);
    }

    internal void Refresh()
    {
        bool reduce = GameSettings.ReduceEffects;
        Color fill = !Enabled ? UiTheme.DisabledFill : _pressed ? (_primary ? UiTheme.AccentDark : UiTheme.PanelAlt) : _primary ? UiTheme.Accent : UiTheme.Panel;
        Color text = !Enabled ? UiTheme.DisabledText : _primary ? UiTheme.TextInverse : UiTheme.Ink;
        Face.style.backgroundColor = fill;
        Label.style.color = text;
        if (Value != null) Value.style.color = text;
        Ring.style.display = _focused && Enabled ? DisplayStyle.Flex : DisplayStyle.None;
        Pointer.style.display = _focused && Enabled ? DisplayStyle.Flex : DisplayStyle.None;
        float s = _focused && Enabled ? (reduce ? 1f : 1.06f) : 1f;
        Holder.style.scale = new Scale(new Vector3(s, s, 1f));
        float push = _pressed ? 6f : 0f;
        Face.style.translate = new Translate(push, push);
        float shadow = (_pressed ? 2f : _focused ? 12f : 8f) * UiTheme.Scale;
        Shadow.style.left = shadow; Shadow.style.top = shadow; Shadow.style.right = -shadow; Shadow.style.bottom = -shadow;
        Shadow.style.display = Enabled ? DisplayStyle.Flex : DisplayStyle.None;
    }
}

/// <summary>
/// A menu's focus model: an ordered list of <see cref="UiItem"/>s, the focused index, and the moves
/// (up/down with wrap, left/right adjust, confirm, back). Built with the Add* methods onto a column of an existing
/// document. <see cref="MenuInput"/> feeds it from the keyboard, gamepads and mouse.
/// </summary>
public class UiNav
{
    private readonly List<UiItem> _items = new List<UiItem>();
    private int _index = -1;

    /// <summary>Called when Cancel / Back is pressed on this menu (null = ignored).</summary>
    public Action Back;
    /// <summary>Raised when the focus moved, a value changed or something was activated; the sound hook.</summary>
    public event Action<Sfx> Sound;

    /// <summary>The rows in focus order.</summary>
    public IReadOnlyList<UiItem> Items => _items;
    /// <summary>The focused row index, or -1.</summary>
    public int Index => _index;
    /// <summary>The focused row.</summary>
    public UiItem Focused => _index >= 0 && _index < _items.Count ? _items[_index] : null;

    private UiItem Row(VisualElement parent, UiItem.Kind kind, string label, bool primary, float width, float height = 84f, int fontSize = UiTheme.BodySize)
    {
        VisualElement face = UiTheme.MakePanel(null, out VisualElement holder, width, height * 0.5f, 8f, primary ? UiTheme.Accent : UiTheme.Panel);
        holder.style.marginBottom = 20f * UiTheme.Scale;
        face.style.paddingTop = face.style.paddingBottom = 0f;
        face.style.height = height * UiTheme.Scale;
        face.style.flexDirection = FlexDirection.Row;
        face.style.alignItems = Align.Center;
        face.style.paddingLeft = face.style.paddingRight = 36f * UiTheme.Scale;
        VisualElement shadow = holder.Q("shadow");

        VisualElement ring = new VisualElement { pickingMode = PickingMode.Ignore };
        ring.style.position = Position.Absolute;
        // The focus ring lies exactly on the button's own outline (no offset): it recolours the border in nav blue
        ring.style.left = 0f; ring.style.top = 0f; ring.style.right = 0f; ring.style.bottom = 0f;
        UiTheme.Radius(ring, height * 0.5f);
        UiTheme.Border(ring, 6f, UiTheme.Nav);
        ring.style.display = DisplayStyle.None;
        holder.Add(ring);

        VisualElement pointer = UiTheme.OutlinedText(null, ">", 44, UiTheme.Nav, true, 3f, TextAnchor.MiddleCenter);
        pointer.style.position = Position.Absolute;
        pointer.style.left = -50f * UiTheme.Scale; pointer.style.top = 0f; pointer.style.bottom = 0f; pointer.style.width = 40f * UiTheme.Scale;
        pointer.style.justifyContent = Justify.Center;
        pointer.style.display = DisplayStyle.None;
        holder.Add(pointer);

        Label text = UiTheme.Text(face, label, fontSize, UiTheme.Ink, true);
        text.style.flexGrow = 1f;
        Label value = null;
        if (kind != UiItem.Kind.Button) { value = UiTheme.Text(face, "", fontSize, UiTheme.Ink, true, TextAnchor.MiddleRight); value.style.minWidth = 150f * UiTheme.Scale; }
        parent.Add(holder);
        UiItem item = new UiItem(kind, holder, face, shadow, ring, pointer, text, value, primary, height);
        item.Refresh();
        _items.Add(item);
        return item;
    }

    /// <summary>Adds a button.</summary>
    public UiItem AddButton(VisualElement parent, string label, Action onActivate, bool primary = false, float width = 520f, float height = 84f, int fontSize = UiTheme.BodySize)
    {
        UiItem item = Row(parent, UiItem.Kind.Button, label, primary, width, height, fontSize);
        item.Activate = onActivate;
        item.Label.style.unityTextAlign = TextAnchor.MiddleCenter;
        return item;
    }

    /// <summary>Adds a 0..1 slider moved in steps.</summary>
    public UiItem AddSlider(VisualElement parent, string label, Func<float> get, Action<float> set, int steps = 10, float width = 780f)
    {
        UiItem item = Row(parent, UiItem.Kind.Slider, label, false, width);
        VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.style.width = 220f * UiTheme.Scale; track.style.height = 22f * UiTheme.Scale;
        track.style.backgroundColor = UiTheme.PanelAlt;
        UiTheme.Border(track, 3f, UiTheme.Ink); UiTheme.Radius(track, 11f);
        track.style.marginRight = 16f * UiTheme.Scale;
        VisualElement fill = new VisualElement { pickingMode = PickingMode.Ignore };
        fill.style.height = new Length(100f, LengthUnit.Percent);
        fill.style.backgroundColor = UiTheme.Accent;
        UiTheme.Radius(fill, 8f);
        track.Add(fill);
        item.Fill = fill;
        item.Face.Insert(1, track);
        void Show() { float v = get(); item.SetFill(v); item.SetValue(Mathf.RoundToInt(v * 100f) + "%"); }
        item.Adjust = dir => { set(Mathf.Clamp01(Mathf.Round(get() * steps + dir) / steps)); Show(); };
        item.Activate = () => { };
        Show();
        return item;
    }

    /// <summary>Adds an On/Off toggle (text plus a tick or cross, never colour alone).</summary>
    public UiItem AddToggle(VisualElement parent, string label, Func<bool> get, Action<bool> set, float width = 780f)
    {
        UiItem item = Row(parent, UiItem.Kind.Toggle, label, false, width);
        void Show() => item.SetValue(get() ? "ON  ✓" : "OFF  ×");
        item.Activate = () => { set(!get()); Show(); };
        item.Adjust = dir => { set(dir > 0); Show(); };
        Show();
        return item;
    }

    /// <summary>Adds a choice among named options.</summary>
    public UiItem AddChoice(VisualElement parent, string label, string[] options, Func<int> get, Action<int> set, float width = 780f)
    {
        UiItem item = Row(parent, UiItem.Kind.Choice, label, false, width);
        void Show() => item.SetValue("< " + options[Mathf.Clamp(get(), 0, options.Length - 1)] + " >");
        item.Adjust = dir => { set((get() + dir + options.Length) % options.Length); Show(); };
        item.Activate = () => item.Adjust(1);
        Show();
        return item;
    }

    /// <summary>Focuses the first enabled row (or the given one).</summary>
    public void FocusFirst(int index = 0)
    {
        SetIndex(Mathf.Clamp(index, 0, Mathf.Max(0, _items.Count - 1)), false);
    }

    /// <summary>Focuses a row, with or without its sound.</summary>
    public void SetIndex(int index, bool sound = true)
    {
        if (_items.Count == 0) return;
        if (_index == index) return;
        if (Focused != null) Focused.SetFocused(false);
        _index = index;
        Focused.SetFocused(true);
        if (sound) Sound?.Invoke(Sfx.UiMove);
    }

    /// <summary>Removes the focus look from every row.</summary>
    public void Blur() { if (Focused != null) Focused.SetFocused(false); _index = -1; }

    /// <summary>Up/down move the focus within the focused row's column (wraps over disabled rows).</summary>
    public void Move(int dir)
    {
        if (_items.Count == 0) return;
        int column = Focused != null ? Focused.Column : _items[0].Column;
        int i = _index < 0 ? (dir > 0 ? -1 : 0) : _index;
        for (int n = 0; n < _items.Count; n++)
        {
            i = (i + dir + _items.Count) % _items.Count;
            if (_items[i].Enabled && _items[i].Column == column) { SetIndex(i); return; }
        }
    }

    /// <summary>
    /// Left/right: changes the focused row's value when it has one (slider, toggle, choice); otherwise moves to the
    /// nearest column that way, onto its enabled row nearest the same height. Returns false when nothing moved or changed.
    /// </summary>
    public bool Sideways(int dir)
    {
        UiItem it = Focused;
        if (it != null && it.Enabled && it.Adjust != null)
        {
            AdjustFocused(dir);
            return true;
        }
        if (it == null || dir == 0) return false;
        int from = it.Column, row = RowOf(_index), best = -1, bestColumn = 0, bestRow = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            UiItem other = _items[i];
            if (!other.Enabled || (other.Column - from) * dir <= 0) continue;
            int columnGap = System.Math.Abs(other.Column - from), rowGap = System.Math.Abs(RowOf(i) - row);
            if (best < 0 || columnGap < bestColumn || (columnGap == bestColumn && rowGap < bestRow)) { best = i; bestColumn = columnGap; bestRow = rowGap; }
        }
        if (best < 0) return false;
        SetIndex(best);
        return true;
    }

    // Position of a row in its own column
    private int RowOf(int index)
    {
        int row = 0;
        for (int i = 0; i < index; i++) if (_items[i].Column == _items[index].Column) row++;
        return row;
    }

    /// <summary>Left/right on the focused row: changes sliders, toggles and choices.</summary>
    public void AdjustFocused(int dir)
    {
        UiItem it = Focused;
        if (it == null || !it.Enabled || it.Adjust == null) return;
        it.Adjust(dir);
        Sound?.Invoke(Sfx.UiToggle);
    }

    /// <summary>Confirms the focused row.</summary>
    public void ConfirmFocused()
    {
        UiItem it = Focused;
        if (it == null || !it.Enabled || it.Activate == null) return;
        it.Press();
        Sound?.Invoke(it.Type == UiItem.Kind.Button ? Sfx.UiSelect : Sfx.UiToggle);
        it.Activate();
    }

    /// <summary>Cancel / Back.</summary>
    public void Cancel()
    {
        if (Back == null) return;
        Sound?.Invoke(Sfx.UiBack);
        Back();
    }

    /// <summary>The index of the row under a panel-space point, or -1.</summary>
    public int Hit(Vector2 panelPoint)
    {
        for (int i = 0; i < _items.Count; i++)
            if (_items[i].Enabled && _items[i].Holder.worldBound.Contains(panelPoint)) return i;
        return -1;
    }
}
