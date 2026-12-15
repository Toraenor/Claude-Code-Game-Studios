using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

/// <summary>
/// Builds the game's UI font asset from Chiron GoRound TC ExtraBold (OFL). The font file ships with the game and the glyphs of
/// <see cref="Characters"/> are drawn in advance; any other character of the font (Chinese, Japanese, Korean) is drawn when first
/// shown. It is a dynamic asset because Unity 6.7's text generator does not support static ones.
/// Menu: PizzaRush/Bake UI Font; batch: -executeMethod UiFontBuilder.Bake.
/// </summary>
public static class UiFontBuilder
{
    /// <summary>The source font, included in the build.</summary>
    public const string SourcePath = "Assets/Fonts/ChironGoRoundTC/ChironGoRoundTC-800EB.ttf";
    /// <summary>The baked asset, loaded by name in <see cref="UiTheme"/>.</summary>
    public const string AssetPath = "Assets/Resources/" + UiTheme.FontResource + ".asset";

    // Line box in em. The font's own (1.45) leaves room for tall Chinese layouts and stretches every panel; this one keeps
    // capitals centred in the line and still holds a full Chinese character.
    private const float Ascent = 0.93f, Descent = 0.23f;

    private const int PointSize = 90, Padding = 9, AtlasWidth = 4096, AtlasHeight = 2048;

    /// <summary>Every character drawn in advance: Western, Central European and Turkish Latin, Vietnamese, Cyrillic, punctuation and symbols.</summary>
    public static string Characters()
    {
        StringBuilder s = new StringBuilder();
        void Range(int from, int to) { for (int c = from; c <= to; c++) s.Append((char)c); }
        Range(0x20, 0x7E);
        Range(0xA0, 0x17E);      // Latin-1 and Latin Extended-A
        s.Append("ƠơƯưȘșȚț");
        Range(0x1EA0, 0x1EF9);   // Vietnamese
        Range(0x400, 0x45F);     // Cyrillic
        s.Append("Ґґ–—‘’‚“”„†•…‰‹›€№™←↑→↓●○★☆✓");
        return s.ToString();
    }

    /// <summary>Rebuilds the font asset from the source font.</summary>
    [MenuItem("PizzaRush/Bake UI Font")]
    public static void Bake()
    {
        Font source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
        FontAsset font = FontAsset.CreateFontAsset(source, PointSize, Padding, GlyphRenderMode.SDFAA, AtlasWidth, AtlasHeight, AtlasPopulationMode.Dynamic, true);
        font.TryAddCharacters(Characters(), out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("UiFontBuilder: not baked: " + missing);

        // Keep the glyphs drawn here in the asset file, so builds start with them
        font.dynamicDataPersistence = DynamicDataPersistence.Persistent;
        // The face is already ExtraBold: labels marked bold must not be thickened or spaced out again
        font.boldStyleWeight = 0f;
        font.boldStyleSpacing = 0f;
        FaceInfo face = font.faceInfo;
        face.ascentLine = Ascent * PointSize;
        face.descentLine = -Descent * PointSize;
        face.lineHeight = (Ascent + Descent) * PointSize;
        font.faceInfo = face;

        AssetDatabase.DeleteAsset(AssetPath);
        AssetDatabase.CreateAsset(font, AssetPath);
        font.atlasTexture.name = "UiFont Atlas";
        font.material.name = "UiFont Material";
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        AssetDatabase.AddObjectToAsset(font.material, font);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        Debug.Log($"UiFontBuilder: baked, {font.atlasTextureCount} atlas, line height {font.faceInfo.lineHeight / font.faceInfo.pointSize:F2} em");
    }
}
