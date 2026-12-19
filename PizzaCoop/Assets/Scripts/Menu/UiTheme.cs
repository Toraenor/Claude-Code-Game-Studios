using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

/// <summary>
/// The Storybook UI look in one place (design/art/alpha-ui-style.md): colour tokens, the font, and builders for
/// the paper-sticker panel (cream face, ink outline, hard offset shadow) and its labels. No other script writes a
/// hex colour or a font name for menus.
/// </summary>
public static class UiTheme
{
    // ---- Tokens (alpha-ui-style.md section 1) ----
    public static readonly Color Panel = Hex("F6E8C8");
    public static readonly Color PanelAlt = Hex("EBD8AE");
    public static readonly Color Ink = Hex("1E1A2B");
    public static readonly Color TextInverse = Hex("FFF6DE");
    public static readonly Color Accent = Hex("D8402E");
    public static readonly Color AccentDark = Hex("A82E20");
    public static readonly Color Nav = Hex("2E9BE0");
    public static readonly Color Beacon = Hex("FF408C");   // the colour of the marker in the world (BeaconBeam.mat)
    public static readonly Color Success = Hex("FFD23F");
    public static readonly Color Danger = Hex("B3261A");
    public static readonly Color DisabledFill = Hex("D9CCAE");
    public static readonly Color DisabledText = Hex("7A7160");
    public static readonly Color Scrim = new Color(0.118f, 0.102f, 0.169f, 0.6f);
    public static readonly Color ScrimFail = new Color(0.165f, 0.122f, 0.29f, 0.7f);

    // ---- Type scale at 1080p ----
    public const int TitleSize = 120, H1Size = 56, BodySize = 30, SmallSize = 24;

    // The panel settings scale a 1280x720 reference; the style numbers are written for 1080p, so convert once.
    private static float _scale = 720f / 1080f;

    /// <summary>Multiplier from the 1080p design numbers to the panel's 1280x720 reference.</summary>
    public static float Scale { get => _scale; set => _scale = Mathf.Max(0.5f, value); }

    /// <summary>Resources name of the baked UI font (made by the editor tool UiFontBuilder).</summary>
    public const string FontResource = "Fonts/UiFont";

    private static FontAsset _font;

    /// <summary>
    /// The game's UI font: an SDF font asset that ships with the game and its usual glyphs already drawn, so the text never
    /// depends on the fonts installed on the player's PC. Display and body text share it; size and colour set them apart.
    /// </summary>
    public static StyleFontDefinition FontDef()
    {
        if (_font == null) _font = Resources.Load<FontAsset>(FontResource);
        if (_font != null) return new StyleFontDefinition(FontDefinition.FromSDFFont(_font));
        Debug.LogError("UiTheme: Resources/" + FontResource + " is missing. Run PizzaRush/Bake UI Font.");
        return new StyleFontDefinition(FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")));
    }

    /// <summary>Colour from a six-digit hex string.</summary>
    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    /// <summary>Sets font, size, colour, weight and alignment of a label. <paramref name="display"/> marks headings and numerals; both roles use the same face.</summary>
    public static void StyleText(Label label, int size, Color color, bool display = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        label.pickingMode = PickingMode.Ignore;
        label.style.fontSize = Mathf.RoundToInt(size * _scale);
        label.style.color = color;
        label.style.unityFontDefinition = FontDef();
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityTextAlign = align;
        label.style.whiteSpace = WhiteSpace.Normal;
    }

    /// <summary>
    /// The in-game HUD look for a label that sits straight on the 3D view: the rounded display face and a hard ink
    /// shadow (offset 2 px, no blur), so cream text stays readable on any background.
    /// </summary>
    public static void HudText(Label label)
    {
        label.style.unityFontDefinition = FontDef();
        label.style.textShadow = new TextShadow { offset = new Vector2(2f, 2f), blurRadius = 0f, color = Ink };
    }

    /// <summary>
    /// Maps a colour written for a dark background (bright cream, green, yellow, light blue, salmon) to the matching ink-on-paper
    /// colour, so HUD scripts with serialized light colours stay readable on a cream chip. The meaning always also has a word.
    /// </summary>
    public static Color OnPaper(Color c)
    {
        if (c.r > 0.9f && c.g > 0.9f) return Ink;                 // cream / light text
        if (c.g > 0.9f && c.r < 0.6f) return Ink;                 // bright green (good): the word says it
        if (c.b > 0.9f) return Nav;                               // light blue
        if (c.r > 0.9f && c.g < 0.5f) return Danger;              // salmon / red (bad)
        if (c.r > 0.9f) return AccentDark;                        // amber (to do, hint)
        return c;
    }

    /// <summary>A plain label in the theme.</summary>
    public static Label Text(VisualElement parent, string text, int size, Color color, bool display = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        Label label = new Label(text);
        StyleText(label, size, color, display, align);
        parent?.Add(label);
        return label;
    }

    /// <summary>A label with a hard ink outline, faked by four offset copies underneath the real text.</summary>
    public static VisualElement OutlinedText(VisualElement parent, string text, int size, Color fill, bool display = true, float outline = 3f, TextAnchor align = TextAnchor.MiddleLeft)
    {
        VisualElement holder = new VisualElement { pickingMode = PickingMode.Ignore };
        float o = outline * _scale;
        foreach (Vector2 d in new[] { new Vector2(-o, 0), new Vector2(o, 0), new Vector2(0, -o), new Vector2(0, o), new Vector2(-o, -o), new Vector2(o, o), new Vector2(-o, o), new Vector2(o, -o) })
        {
            Label back = Text(holder, text, size, Ink, display, align);
            back.style.position = Position.Absolute;
            back.style.left = d.x; back.style.top = d.y; back.style.right = -d.x; back.style.bottom = -d.y;
        }
        Label face = Text(holder, text, size, fill, display, align);
        holder.userData = new Label[] { face };
        parent?.Add(holder);
        return holder;
    }

    /// <summary>Changes the text of an <see cref="OutlinedText"/> holder (its copies and its face).</summary>
    public static void SetOutlined(VisualElement holder, string text)
    {
        foreach (VisualElement child in holder.Children()) if (child is Label l) l.text = text;
    }

    /// <summary>Sets the same radius on all four corners.</summary>
    public static void Radius(VisualElement e, float r)
    {
        r *= _scale;
        e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
    }

    /// <summary>Sets the same border on all four sides.</summary>
    public static void Border(VisualElement e, float width, Color color)
    {
        width *= _scale;
        e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = width;
        e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = color;
    }

    /// <summary>
    /// A paper panel: <paramref name="holder"/> positions it (and carries the hard shadow); <paramref name="face"/> is where the
    /// content goes. Cream fill, 4 px ink border, rounded corners, shadow 8 px down and right.
    /// </summary>
    public static VisualElement MakePanel(VisualElement parent, out VisualElement holder, float width = -1f, float radius = 28f, float shadow = 8f, Color? fill = null)
    {
        holder = new VisualElement { pickingMode = PickingMode.Ignore };
        if (width > 0f) holder.style.width = width * _scale;
        VisualElement back = new VisualElement { pickingMode = PickingMode.Ignore, name = "shadow" };
        back.style.position = Position.Absolute;
        back.style.left = shadow * _scale; back.style.top = shadow * _scale; back.style.right = -shadow * _scale; back.style.bottom = -shadow * _scale;
        back.style.backgroundColor = Ink;
        Radius(back, radius);
        holder.Add(back);
        VisualElement face = new VisualElement { pickingMode = PickingMode.Ignore, name = "face" };
        face.style.backgroundColor = fill ?? Panel;
        Border(face, 4f, Ink);
        Radius(face, radius);
        face.style.paddingLeft = face.style.paddingRight = 24f * _scale;
        face.style.paddingTop = face.style.paddingBottom = 20f * _scale;
        holder.Add(face);
        parent?.Add(holder);
        return face;
    }

    /// <summary>A full-screen layer (absolute, all edges 0) for a screen's content.</summary>
    public static VisualElement Layer(VisualElement parent, Color? back = null)
    {
        VisualElement layer = new VisualElement { pickingMode = PickingMode.Ignore };
        layer.style.position = Position.Absolute;
        layer.style.left = layer.style.right = layer.style.top = layer.style.bottom = 0f;
        if (back.HasValue) layer.style.backgroundColor = back.Value;
        parent?.Add(layer);
        return layer;
    }

}
