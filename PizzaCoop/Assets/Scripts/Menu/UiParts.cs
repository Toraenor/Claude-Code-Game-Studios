using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Small drawn icons for the menus (flat shapes with an ink outline: no image assets are needed).</summary>
public static class UiParts
{
    /// <summary>A pizza: crust circle, cheese circle, pepperoni dots.</summary>
    public static VisualElement Pizza(VisualElement parent, float size)
    {
        float s = size * UiTheme.Scale;
        VisualElement crust = Circle(parent, s, UiTheme.Hex("D9913A"), 4f);
        VisualElement cheese = Circle(crust, s * 0.78f, UiTheme.Success, 0f);
        cheese.style.position = Position.Absolute;
        cheese.style.left = s * 0.11f - 4f * UiTheme.Scale; cheese.style.top = s * 0.11f - 4f * UiTheme.Scale;
        foreach (Vector2 p in new[] { new Vector2(0.28f, 0.3f), new Vector2(0.58f, 0.25f), new Vector2(0.42f, 0.58f), new Vector2(0.68f, 0.56f) })
        {
            VisualElement dot = Circle(crust, s * 0.16f, UiTheme.Accent, 2f);
            dot.style.position = Position.Absolute;
            dot.style.left = p.x * s; dot.style.top = p.y * s;
        }
        return crust;
    }

    /// <summary>A filled circle with an ink border.</summary>
    public static VisualElement Circle(VisualElement parent, float diameter, Color fill, float border)
    {
        VisualElement c = new VisualElement { pickingMode = PickingMode.Ignore };
        c.style.width = diameter; c.style.height = diameter;
        c.style.backgroundColor = fill;
        UiTheme.Radius(c, diameter * 0.5f / UiTheme.Scale);
        if (border > 0f) UiTheme.Border(c, border, UiTheme.Ink);
        parent?.Add(c);
        return c;
    }

    /// <summary>A star made of two rotated squares; filled = butter yellow, empty = pale with the same outline (shape and fill differ, not colour alone).</summary>
    public static VisualElement Star(VisualElement parent, float size, bool filled)
    {
        float s = size * UiTheme.Scale;
        VisualElement holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.style.width = s; holder.style.height = s;
        for (int i = 0; i < 2; i++)
        {
            VisualElement sq = new VisualElement { pickingMode = PickingMode.Ignore };
            float side = s * 0.68f;
            sq.style.position = Position.Absolute;
            sq.style.width = side; sq.style.height = side;
            sq.style.left = (s - side) * 0.5f; sq.style.top = (s - side) * 0.5f;
            sq.style.backgroundColor = filled ? UiTheme.Success : UiTheme.PanelAlt;
            UiTheme.Border(sq, 3f, UiTheme.Ink);
            UiTheme.Radius(sq, 6f);
            sq.style.rotate = new Rotate(new Angle(i * 45f, AngleUnit.Degree));
            holder.Add(sq);
        }
        // Hide the inner outline where the squares overlap: a fill-coloured square on top
        VisualElement core = new VisualElement { pickingMode = PickingMode.Ignore };
        float c = s * 0.5f;
        core.style.position = Position.Absolute;
        core.style.width = c; core.style.height = c;
        core.style.left = (s - c) * 0.5f; core.style.top = (s - c) * 0.5f;
        core.style.backgroundColor = filled ? UiTheme.Success : UiTheme.PanelAlt;
        UiTheme.Radius(core, 4f);
        holder.Add(core);
        parent?.Add(holder);
        return holder;
    }

    /// <summary>A pill with an ink border (a tag such as "READY").</summary>
    public static VisualElement Pill(VisualElement parent, string text, Color fill, Color textColor, int size = 24)
    {
        VisualElement pill = new VisualElement { pickingMode = PickingMode.Ignore };
        pill.style.backgroundColor = fill;
        UiTheme.Border(pill, 3f, UiTheme.Ink);
        UiTheme.Radius(pill, 40f);
        pill.style.paddingLeft = pill.style.paddingRight = 20f * UiTheme.Scale;
        pill.style.paddingTop = pill.style.paddingBottom = 4f * UiTheme.Scale;
        UiTheme.Text(pill, text, size, textColor, true, TextAnchor.MiddleCenter);
        parent?.Add(pill);
        return pill;
    }
}
