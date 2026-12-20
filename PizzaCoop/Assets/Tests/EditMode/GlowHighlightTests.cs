using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The user's request of 2026-12-20: the thing the cook's act button would use glows instead of a text prompt. The
/// highlight adds the glow to every toon part, puts it back when it moves on, and leaves alone a tint set by someone
/// else and a part with no glow.
/// </summary>
public class GlowHighlightTests
{
    private static readonly int GlowId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly Color Glow = new Color(0.3f, 0.24f, 0.06f);

    private Material _toon;
    private Material _plain;
    private GameObject _crate;
    private GameObject _other;
    private GlowHighlight _highlight;

    [SetUp]
    public void SetUp()
    {
        Shader toon = Shader.Find("PizzaRush/StorybookToon");
        Assert.IsNotNull(toon, "the Storybook toon shader is in the project");
        _toon = new Material(toon);
        _plain = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        _crate = Part("Crate", _toon);
        Part("Lid", _toon).transform.SetParent(_crate.transform);
        Part("Label", _plain).transform.SetParent(_crate.transform);
        _other = Part("Other", _toon);
        _highlight = new GlowHighlight();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_crate);
        Object.DestroyImmediate(_other);
        Object.DestroyImmediate(_toon);
        Object.DestroyImmediate(_plain);
    }

    private static GameObject Part(string name, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static Renderer RendererOf(GameObject root, string name) =>
        root.name == name ? root.GetComponent<Renderer>() : root.transform.Find(name).GetComponent<Renderer>();

    private static MaterialPropertyBlock BlockOf(Renderer r)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        return block;
    }

    [Test]
    public void Show_ACrate_MakesEveryToonPartGlow()
    {
        _highlight.Show(_crate.transform, Glow);

        foreach (string part in new[] { "Crate", "Lid" })
            Assert.AreEqual(Glow, BlockOf(RendererOf(_crate, part)).GetColor(GlowId), part);
        Assert.AreEqual(_crate.transform, _highlight.Target);
    }

    [Test]
    public void Show_APartWithNoGlow_LeavesItAlone()
    {
        _highlight.Show(_crate.transform, Glow);

        Assert.IsFalse(RendererOf(_crate, "Label").HasPropertyBlock());
    }

    [Test]
    public void Show_AnotherTarget_PutsTheFirstBackWithNoBlock()
    {
        _highlight.Show(_crate.transform, Glow);

        _highlight.Show(_other.transform, Glow);

        Assert.IsFalse(RendererOf(_crate, "Crate").HasPropertyBlock(), "the crate batches as before");
        Assert.IsFalse(RendererOf(_crate, "Lid").HasPropertyBlock());
        Assert.AreEqual(Glow, BlockOf(_other.GetComponent<Renderer>()).GetColor(GlowId));
    }

    [Test]
    public void Clear_ATintedPart_KeepsTheTintWithoutTheGlow()
    {
        Renderer crate = _crate.GetComponent<Renderer>();
        Color tint = new Color(0.9f, 0.2f, 0.1f);
        MaterialPropertyBlock own = new MaterialPropertyBlock();
        own.SetColor(BaseColorId, tint);
        crate.SetPropertyBlock(own);
        _highlight.Show(_crate.transform, Glow);

        _highlight.Clear();

        MaterialPropertyBlock block = BlockOf(crate);
        Assert.AreEqual(tint, block.GetColor(BaseColorId), "the tint stays");
        Assert.AreEqual(_toon.GetColor(GlowId), block.GetColor(GlowId), "no glow left");
        Assert.IsNull(_highlight.Target);
    }

    [Test]
    public void Show_Null_HighlightsNothing()
    {
        _highlight.Show(_crate.transform, Glow);

        _highlight.Show(null, Glow);

        Assert.IsNull(_highlight.Target);
        Assert.IsFalse(RendererOf(_crate, "Crate").HasPropertyBlock());
    }
}
