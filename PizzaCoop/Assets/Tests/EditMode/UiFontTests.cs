using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TextCore.Text;

/// <summary>The UI font ships with the game (no OS font), and covers the languages the game may be translated to.</summary>
public class UiFontTests
{
    private static FontAsset Load() => Resources.Load<FontAsset>(UiTheme.FontResource);

    [Test]
    public void Font_ShipsItsOwnFile_WithABakedAtlas()
    {
        FontAsset font = Load();
        Assert.IsNotNull(font, "run PizzaRush/Bake UI Font");
        Assert.AreEqual(AtlasPopulationMode.Dynamic, font.atlasPopulationMode, "DynamicOS would read the player's fonts");
        Assert.IsTrue(font.sourceFontFile != null, "source font file");
        Assert.IsTrue(font.atlasTexture != null && font.atlasTexture.width > 1, "atlas texture");
        Assert.IsTrue(font.material != null, "material");
    }

    [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz 0123456789 .,:;!?'\"()[]<>+-*/%&@#$", TestName = "English")]
    [TestCase("✓×•…–—’“”", TestName = "Symbols")]
    [TestCase("àâçéèêëîïôùûüœæ ñáíóú¿¡ äöß ãõ åøæ", TestName = "Western Europe")]
    [TestCase("ąćęłńóśźż čďěňřšťůž őű ăâîșț ğış İ", TestName = "Central Europe and Turkish")]
    [TestCase("абвгдеёжзийклмнопрстуфхцчшщъыьэюя іїєґ", TestName = "Cyrillic")]
    [TestCase("ăâđêôơư ạảấầẩẫậ ẹẻẽếềểễệ ỉịọỏốồổỗộ ụủứừửữự ỳỵỷỹ", TestName = "Vietnamese")]
    [TestCase("你好，開始遊戲。比萨饼外卖", TestName = "Chinese")]
    [TestCase("ピザを届けよう、急げ！", TestName = "Japanese")]
    [TestCase("피자를 배달하세요", TestName = "Korean")]
    public void Font_CoversLanguage(string sample)
    {
        FontAsset font = Load();
        List<char> missing = new List<char>();
        foreach (char c in sample) if (!font.TryGetGlyphIndex(c, out uint glyph) || glyph == 0) missing.Add(c);
        Assert.IsEmpty(missing, "missing: " + string.Join(" ", missing));
    }
}
