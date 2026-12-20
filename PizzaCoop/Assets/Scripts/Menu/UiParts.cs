using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Small drawn icons for the menus (flat shapes with an ink outline: no image assets are needed).</summary>
public static class UiParts
{
    /// <summary>
    /// A pizza drawn as vector art (Painter2D, crisp at any size): hard ink shadow, shaded crust, sauce ring, wobbly melted
    /// cheese with highlights, slice cuts, evenly spread pepperoni with grease flecks and three basil leaves.
    /// </summary>
    public static VisualElement Pizza(VisualElement parent, float size)
    {
        float S = size * UiTheme.Scale;
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.width = S; art.style.height = S;
        art.generateVisualContent += ctx => PaintPizza(ctx.painter2D, S);
        parent?.Add(art);
        return art;
    }

    private static Vector2 Polar(Vector2 c, float radius, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
    }

    private static void Disc(Painter2D p, Vector2 c, float r, Color fill, Color? stroke = null, float width = 0f)
    {
        p.BeginPath();
        p.Arc(c, r, 0f, 360f);
        p.ClosePath();
        p.fillColor = fill;
        p.Fill();
        if (stroke.HasValue && width > 0f) { p.lineWidth = width; p.strokeColor = stroke.Value; p.Stroke(); }
    }

    private static void ArcLine(Painter2D p, Vector2 c, float r, float from, float to, Color color, float width)
    {
        p.BeginPath();
        p.Arc(c, r, from, to);
        p.lineWidth = width; p.strokeColor = color; p.lineCap = LineCap.Round;
        p.Stroke();
    }

    private static void PaintPizza(Painter2D p, float S)
    {
        Vector2 c = new Vector2(S * 0.46f, S * 0.46f);
        float R = S * 0.43f;
        float line = Mathf.Max(2.5f, S * 0.026f);
        p.lineJoin = LineJoin.Round;
        p.lineCap = LineCap.Round;

        // hard shadow, like every panel
        Disc(p, c + new Vector2(S * 0.05f, S * 0.055f), R, UiTheme.Ink);

        // crust, with a lit upper-left rim and a shaded lower-right rim
        Disc(p, c, R, UiTheme.Hex("E3A24B"), UiTheme.Ink, line);
        ArcLine(p, c, R - S * 0.045f, 195f, 265f, UiTheme.Hex("F4C97F"), S * 0.032f);
        ArcLine(p, c, R - S * 0.045f, 15f, 100f, UiTheme.Hex("C47E2E"), S * 0.032f);

        // sauce showing at the edge, then the cheese on top of it
        Disc(p, c, R * 0.85f, UiTheme.Hex("C8412B"), UiTheme.Hex("8E2A1C"), S * 0.012f);
        p.BeginPath();
        const int n = 72;
        for (int i = 0; i <= n; i++)
        {
            float a = i * 2f * Mathf.PI / n;
            float r = R * 0.76f * (1f + 0.035f * Mathf.Sin(6f * a + 0.7f) + 0.025f * Mathf.Sin(11f * a));
            Vector2 q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (i == 0) p.MoveTo(q); else p.LineTo(q);
        }
        p.ClosePath();
        p.fillColor = UiTheme.Success; p.Fill();
        p.lineWidth = S * 0.014f; p.strokeColor = UiTheme.Hex("D9A21B"); p.Stroke();

        // melted-cheese highlights
        Disc(p, c + new Vector2(-R * 0.30f, -R * 0.32f), R * 0.17f, new Color(1f, 0.93f, 0.55f, 0.75f));
        Disc(p, c + new Vector2(R * 0.12f, -R * 0.52f), R * 0.07f, new Color(1f, 0.93f, 0.55f, 0.75f));
        Disc(p, c + new Vector2(-R * 0.55f, R * 0.12f), R * 0.06f, new Color(1f, 0.93f, 0.55f, 0.75f));

        // slice cuts
        for (int k = 0; k < 8; k++)
        {
            p.BeginPath();
            p.MoveTo(Polar(c, R * 0.07f, k * 45f + 22.5f));
            p.LineTo(Polar(c, R * 0.80f, k * 45f + 22.5f));
            p.lineWidth = S * 0.011f; p.strokeColor = new Color(0.65f, 0.42f, 0.12f, 0.55f); p.Stroke();
        }

        // pepperoni: one in the middle, six round it, none touching
        float pr = R * 0.17f;
        DrawPepperoni(p, c + new Vector2(R * 0.01f, R * 0.02f), pr, S);
        for (int k = 0; k < 6; k++)
            DrawPepperoni(p, Polar(c, R * 0.47f, 15f + 60f * k + (k % 2 == 0 ? 4f : -4f)), pr * (k % 2 == 0 ? 1f : 0.92f), S);

        // basil
        for (int k = 0; k < 3; k++) DrawLeaf(p, Polar(c, R * 0.62f, 45f + 120f * k), 45f + 120f * k + 90f, R * 0.17f, S);
    }

    private static void DrawPepperoni(Painter2D p, Vector2 c, float r, float S)
    {
        Disc(p, c, r, UiTheme.Hex("C23424"), UiTheme.Ink, Mathf.Max(2f, S * 0.02f));
        ArcLine(p, c, r * 0.68f, 20f, 300f, UiTheme.Hex("8E2218"), S * 0.011f);
        Disc(p, c + new Vector2(-r * 0.32f, -r * 0.34f), r * 0.16f, UiTheme.Hex("E8695A"));
        Disc(p, c + new Vector2(r * 0.30f, r * 0.12f), r * 0.1f, UiTheme.Hex("8E2218"));
    }

    private static void DrawLeaf(Painter2D p, Vector2 c, float degrees, float length, float S)
    {
        float a = degrees * Mathf.Deg2Rad;
        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        Vector2 n = new Vector2(-d.y, d.x);
        float w = length * 0.42f;
        Vector2 tip1 = c + d * (length * 0.5f), tip2 = c - d * (length * 0.5f);
        p.BeginPath();
        p.MoveTo(tip2);
        p.BezierCurveTo(c - d * (length * 0.25f) + n * w, c + d * (length * 0.25f) + n * w, tip1);
        p.BezierCurveTo(c + d * (length * 0.25f) - n * w, c - d * (length * 0.25f) - n * w, tip2);
        p.ClosePath();
        p.fillColor = UiTheme.Hex("3FA34D"); p.Fill();
        p.lineWidth = Mathf.Max(2f, S * 0.016f); p.strokeColor = UiTheme.Ink; p.Stroke();
        p.BeginPath(); p.MoveTo(tip2); p.LineTo(tip1);
        p.lineWidth = S * 0.008f; p.strokeColor = UiTheme.Hex("1F6B2C"); p.Stroke();
    }

    /// <summary>A chunky right-pointing arrow (butter yellow, ink outline).</summary>
    public static VisualElement Arrow(VisualElement parent, float width, float height)
    {
        float W = width * UiTheme.Scale, H = height * UiTheme.Scale;
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.width = W; art.style.height = H;
        art.generateVisualContent += ctx =>
        {
            Painter2D p = ctx.painter2D;
            float line = Mathf.Max(2.5f, H * 0.07f);
            float b = line;
            Vector2[] pts =
            {
                new Vector2(b, H * 0.32f), new Vector2(W * 0.58f, H * 0.32f), new Vector2(W * 0.58f, b),
                new Vector2(W - b, H * 0.5f),
                new Vector2(W * 0.58f, H - b), new Vector2(W * 0.58f, H * 0.68f), new Vector2(b, H * 0.68f),
            };
            // shadow, then the arrow
            for (int pass = 0; pass < 2; pass++)
            {
                Vector2 off = pass == 0 ? new Vector2(H * 0.06f, H * 0.07f) : Vector2.zero;
                p.BeginPath();
                p.MoveTo(pts[0] + off);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i] + off);
                p.ClosePath();
                p.fillColor = pass == 0 ? UiTheme.Ink : UiTheme.Success;
                p.Fill();
                if (pass == 1) { p.lineJoin = LineJoin.Round; p.lineWidth = line; p.strokeColor = UiTheme.Ink; p.Stroke(); }
            }
        };
        parent?.Add(art);
        return art;
    }

    /// <summary>A flat pizza box seen from above: cardboard, lid line, a pepperoni stamp.</summary>
    public static VisualElement Box(VisualElement parent, float size)
    {
        float S = size * UiTheme.Scale;
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.width = S; art.style.height = S;
        art.generateVisualContent += ctx =>
        {
            Painter2D p = ctx.painter2D;
            float line = Mathf.Max(2.5f, S * 0.03f);
            float m = S * 0.06f, side = S * 0.82f;
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            // shadow
            p.BeginPath(); RoundRect(p, m + S * 0.05f, m + S * 0.055f, side, side, S * 0.06f); p.fillColor = UiTheme.Ink; p.Fill();
            // lid
            p.BeginPath(); RoundRect(p, m, m, side, side, S * 0.06f);
            p.fillColor = UiTheme.Hex("D9A55C"); p.Fill();
            p.lineWidth = line; p.strokeColor = UiTheme.Ink; p.Stroke();
            // inner lid line
            p.BeginPath(); RoundRect(p, m + S * 0.07f, m + S * 0.07f, side - S * 0.14f, side - S * 0.14f, S * 0.035f);
            p.lineWidth = S * 0.012f; p.strokeColor = UiTheme.Hex("A9763A"); p.Stroke();
            // pepperoni stamp
            Vector2 c = new Vector2(m + side * 0.5f, m + side * 0.5f);
            p.BeginPath(); p.Arc(c, side * 0.2f, 0f, 360f); p.ClosePath(); p.fillColor = UiTheme.Accent; p.Fill();
            p.lineWidth = line * 0.8f; p.strokeColor = UiTheme.Ink; p.Stroke();
            p.BeginPath(); p.Arc(c, side * 0.12f, 20f, 300f); p.lineWidth = S * 0.012f; p.strokeColor = UiTheme.Hex("8E2218"); p.Stroke();
        };
        parent?.Add(art);
        return art;
    }

    private static void RoundRect(Painter2D p, float x, float y, float w, float h, float r)
    {
        p.MoveTo(new Vector2(x + r, y));
        p.LineTo(new Vector2(x + w - r, y));
        p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + r), r);
        p.LineTo(new Vector2(x + w, y + h - r));
        p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - r, y + h), r);
        p.LineTo(new Vector2(x + r, y + h));
        p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - r), r);
        p.LineTo(new Vector2(x, y + r));
        p.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
        p.ClosePath();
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

    /// <summary>A chunky five-pointed star; filled = butter yellow with a hard shadow, empty = pale and flat with the same outline (not colour alone).</summary>
    public static VisualElement Star(VisualElement parent, float size, bool filled)
    {
        float S = size * UiTheme.Scale;
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.width = S; art.style.height = S;
        art.generateVisualContent += ctx =>
        {
            Painter2D p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            float line = Mathf.Max(2f, S * 0.06f);
            Vector2 centre = new Vector2(S * 0.5f, S * 0.53f);
            for (int pass = filled ? 0 : 1; pass < 2; pass++)
            {
                Vector2 c = pass == 0 ? centre + new Vector2(S * 0.05f, S * 0.06f) : centre;
                p.BeginPath();
                for (int k = 0; k < 10; k++)
                {
                    Vector2 point = Polar(c, S * (k % 2 == 0 ? 0.46f : 0.25f), k * 36f - 90f);
                    if (k == 0) p.MoveTo(point); else p.LineTo(point);
                }
                p.ClosePath();
                p.fillColor = pass == 0 ? UiTheme.Ink : filled ? UiTheme.Success : UiTheme.PanelAlt;
                p.Fill();
                p.lineWidth = line; p.strokeColor = UiTheme.Ink; p.Stroke();
            }
        };
        parent?.Add(art);
        return art;
    }

    /// <summary>A padlock (story 019): an ink shackle over a rounded body with a keyhole, so "locked" is a shape, not a colour.</summary>
    public static VisualElement Lock(VisualElement parent, float size)
    {
        float S = size * UiTheme.Scale;
        VisualElement art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.style.width = S; art.style.height = S;
        art.generateVisualContent += ctx =>
        {
            Painter2D p = ctx.painter2D;
            float line = Mathf.Max(2f, S * 0.09f);
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            // shackle
            p.BeginPath();
            p.MoveTo(new Vector2(S * 0.3f, S * 0.5f));
            p.LineTo(new Vector2(S * 0.3f, S * 0.32f));
            p.Arc(new Vector2(S * 0.5f, S * 0.32f), S * 0.2f, 180f, 360f);
            p.LineTo(new Vector2(S * 0.7f, S * 0.5f));
            p.lineWidth = line * 1.4f; p.strokeColor = UiTheme.Ink; p.Stroke();
            // body
            p.BeginPath();
            p.MoveTo(new Vector2(S * 0.16f, S * 0.46f));
            p.LineTo(new Vector2(S * 0.84f, S * 0.46f));
            p.LineTo(new Vector2(S * 0.84f, S * 0.92f));
            p.LineTo(new Vector2(S * 0.16f, S * 0.92f));
            p.ClosePath();
            p.fillColor = UiTheme.Success; p.Fill();
            p.lineWidth = line; p.strokeColor = UiTheme.Ink; p.Stroke();
            // keyhole
            p.BeginPath();
            p.Arc(new Vector2(S * 0.5f, S * 0.64f), S * 0.07f, 0f, 360f);
            p.ClosePath();
            p.fillColor = UiTheme.Ink; p.Fill();
            p.BeginPath();
            p.MoveTo(new Vector2(S * 0.5f, S * 0.66f));
            p.LineTo(new Vector2(S * 0.5f, S * 0.8f));
            p.lineWidth = line; p.Stroke();
        };
        parent?.Add(art);
        return art;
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
