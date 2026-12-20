using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the placeholder ingredient icons of the order tickets (story 020): flat shapes with a dark ink outline, in the
/// storybook style, 128x128 PNGs with a transparent background in Assets/Textures/Icons/Ingredients/, imported as
/// sprites and linked to each ingredient asset's icon when it has none. Each is told apart by its shape, never by its
/// colour alone: sauce a drop, cheese a wedge with holes, pepperoni a round slice with dots, mushrooms a whole mushroom
/// (cap and stem), sliced mushrooms flat cross-sections (cream flesh in a brown skin), dough a round base.
/// A PNG is drawn only when missing, so a hand-drawn replacement is kept.
/// Menu: PizzaRush/Create Ingredient Icons. Also called by KitchenSceneBuilder. Command line:
/// -executeMethod IngredientIconBuilder.CreateIcons.
/// </summary>
public static class IngredientIconBuilder
{
    private const string Folder = "Assets/Textures/Icons/Ingredients";
    private const string PizzaIconPath = "Assets/Textures/Icons/pizza.png";
    private const int Size = 128;
    private const float Line = 5f;
    private static readonly Color Ink = new Color(0.17f, 0.12f, 0.1f);

    // One flat shape: its distance (pixels, negative inside), its fill and the width of its ink outline (0 for none)
    private readonly struct Layer
    {
        public readonly Func<Vector2, float> Shape;
        public readonly Color Fill;
        public readonly float Outline;

        public Layer(Func<Vector2, float> shape, Color fill, float outline)
        {
            Shape = shape;
            Fill = fill;
            Outline = outline;
        }
    }

    /// <summary>Draws the missing icons and links every ingredient without one. Returns false when a drawn icon could not be linked.</summary>
    [MenuItem("PizzaRush/Create Ingredient Icons")]
    public static bool CreateIcons()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Textures");
        DrivingTestSceneBuilder.EnsureFolder("Assets/Textures/Icons");
        DrivingTestSceneBuilder.EnsureFolder(Folder);
        bool ok = true;
        foreach (string guid in AssetDatabase.FindAssets("t:IngredientDefinition"))
        {
            IngredientDefinition ingredient = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (ingredient.icon != null) continue;
            Layer[] drawing = Drawing(ingredient.id);
            if (drawing == null)
            {
                Debug.LogWarning("IngredientIconBuilder: no drawing for '" + ingredient.id + "'; its tickets show its name. Give it an icon by hand.");
                continue;
            }
            string path = Folder + "/" + ingredient.id + ".png";
            if (!File.Exists(path)) Save(path, drawing);
            ingredient.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            EditorUtility.SetDirty(ingredient);
            ok &= ingredient.icon != null;
        }
        AssetDatabase.SaveAssets();
        return ok;
    }

    /// <summary>
    /// The pizza icon of the rack's badge (the user's request of 2026-12-20: how many boxed pizzas wait in the rack),
    /// drawn when it is missing. Null when it could not be made.
    /// </summary>
    public static Sprite PizzaIcon()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Textures");
        DrivingTestSceneBuilder.EnsureFolder("Assets/Textures/Icons");
        if (!File.Exists(PizzaIconPath))
        {
            Color pepperoni = new Color(0.63f, 0.11f, 0.11f);
            Save(PizzaIconPath, new[]
            {
                new Layer(Circle(64f, 64f, 54f), new Color(0.86f, 0.6f, 0.3f), Line),
                new Layer(Circle(64f, 64f, 43f), new Color(0.78f, 0.13f, 0.17f), 0f),
                new Layer(Circle(64f, 64f, 39f), new Color(0.98f, 0.84f, 0.38f), 0f),
                new Layer(Circle(46f, 80f, 8f), pepperoni, 3f),
                new Layer(Circle(82f, 84f, 8f), pepperoni, 3f),
                new Layer(Circle(64f, 58f, 8f), pepperoni, 3f),
                new Layer(Circle(88f, 48f, 8f), pepperoni, 3f),
                new Layer(Circle(44f, 44f, 8f), pepperoni, 3f),
            });
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(PizzaIconPath);
    }

    // Writes a drawing as a PNG and imports it as a sprite with see-through edges
    private static void Save(string path, Layer[] drawing)
    {
        File.WriteAllBytes(path, Draw(drawing));
        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        Debug.Log("IngredientIconBuilder: drew " + path);
    }

    // ---- The drawings (pixels, y up, on a 128 square) ----

    private static Layer[] Drawing(string id)
    {
        switch (id)
        {
            case "dough":
                return new[]
                {
                    new Layer(Circle(64f, 64f, 50f), new Color(0.88f, 0.76f, 0.55f), Line),
                    new Layer(Circle(64f, 64f, 38f), new Color(0.97f, 0.91f, 0.76f), 0f),
                };
            case "sauce":
                return new[]
                {
                    new Layer(Union(Circle(64f, 50f, 34f), Polygon(new Vector2(64f, 120f), new Vector2(34f, 62f), new Vector2(94f, 62f))), new Color(0.78f, 0.13f, 0.17f), Line),
                    new Layer(Ellipse(52f, 56f, 7f, 12f), new Color(0.97f, 0.6f, 0.58f), 0f),
                };
            case "cheese":
                return new[]
                {
                    new Layer(Polygon(new Vector2(14f, 28f), new Vector2(114f, 28f), new Vector2(114f, 100f)), new Color(0.97f, 0.79f, 0.28f), Line),
                    new Layer(Circle(86f, 48f, 9f), new Color(0.86f, 0.62f, 0.16f), 3f),
                    new Layer(Circle(102f, 72f, 7f), new Color(0.86f, 0.62f, 0.16f), 3f),
                    new Layer(Circle(64f, 40f, 6f), new Color(0.86f, 0.62f, 0.16f), 3f),
                };
            case "pepperoni":
                return new[]
                {
                    new Layer(Circle(64f, 64f, 48f), new Color(0.63f, 0.11f, 0.11f), Line),
                    new Layer(Circle(44f, 78f, 7f), new Color(0.9f, 0.55f, 0.45f), 0f),
                    new Layer(Circle(80f, 86f, 7f), new Color(0.9f, 0.55f, 0.45f), 0f),
                    new Layer(Circle(64f, 58f, 7f), new Color(0.9f, 0.55f, 0.45f), 0f),
                    new Layer(Circle(88f, 48f, 7f), new Color(0.9f, 0.55f, 0.45f), 0f),
                    new Layer(Circle(42f, 42f, 7f), new Color(0.9f, 0.55f, 0.45f), 0f),
                };
            case "mushrooms":
                return new[]
                {
                    new Layer(Box(64f, 40f, 15f, 24f, 6f), new Color(0.95f, 0.9f, 0.8f), Line),
                    new Layer(Intersect(Ellipse(64f, 60f, 52f, 44f), p => 60f - p.y), new Color(0.61f, 0.42f, 0.27f), Line),
                    new Layer(Circle(46f, 80f, 6f), new Color(0.93f, 0.85f, 0.72f), 0f),
                    new Layer(Circle(72f, 92f, 5f), new Color(0.93f, 0.85f, 0.72f), 0f),
                    new Layer(Circle(86f, 72f, 5f), new Color(0.93f, 0.85f, 0.72f), 0f),
                };
            case "sliced-mushrooms":
                // Two flat cross-sections, cream flesh in a thin brown skin: clearly cut, not a whole mushroom
                Func<Vector2, float> a = Slice(44f, 56f), b = Slice(84f, 72f);
                Color skin = new Color(0.61f, 0.42f, 0.27f), flesh = new Color(0.96f, 0.9f, 0.78f);
                return new[]
                {
                    new Layer(a, skin, Line), new Layer(p => a(p) + 5f, flesh, 0f),
                    new Layer(b, skin, Line), new Layer(p => b(p) + 5f, flesh, 0f),
                };
            default:
                return null;
        }
    }

    // A mushroom cut through its middle: a half-oval cap on a short stem, centred on (x, y)
    private static Func<Vector2, float> Slice(float x, float y) =>
        Union(Intersect(Ellipse(x, y + 4f, 30f, 24f), p => y + 4f - p.y), Box(x, y - 10f, 8f, 14f, 3f));

    private static byte[] Draw(Layer[] layers)
    {
        Color[] pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                Color c = Color.clear;
                foreach (Layer layer in layers)
                {
                    float d = layer.Shape(p);
                    if (layer.Outline > 0f) c = Over(c, Ink, Mathf.Clamp01(layer.Outline + 0.5f - d));
                    c = Over(c, layer.Fill, Mathf.Clamp01(0.5f - d));
                }
                pixels[y * Size + x] = c;
            }
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        byte[] png = texture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(texture);
        return png;
    }

    // An opaque colour laid over another with this coverage
    private static Color Over(Color under, Color paint, float cover)
    {
        if (cover <= 0f) return under;
        float alpha = cover + under.a * (1f - cover);
        Color rgb = (paint * cover + under * under.a * (1f - cover)) / alpha;
        return new Color(rgb.r, rgb.g, rgb.b, alpha);
    }

    // ---- Shapes as distances ----

    private static Func<Vector2, float> Circle(float x, float y, float r) => p => (p - new Vector2(x, y)).magnitude - r;

    private static Func<Vector2, float> Ellipse(float x, float y, float rx, float ry) =>
        p => (new Vector2((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);

    private static Func<Vector2, float> Box(float x, float y, float halfX, float halfY, float round) => p =>
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x - x) - halfX + round, Mathf.Abs(p.y - y) - halfY + round);
        return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
    };

    private static Func<Vector2, float> Polygon(params Vector2[] v) => p =>
    {
        float best = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 e = v[i] - v[j], w = p - v[j];
            best = Mathf.Min(best, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude)).magnitude);
            if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < v[j].x + (p.y - v[j].y) * e.x / e.y) inside = !inside;
        }
        return inside ? -best : best;
    };

    private static Func<Vector2, float> Union(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Min(a(p), b(p));

    private static Func<Vector2, float> Intersect(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));
}
