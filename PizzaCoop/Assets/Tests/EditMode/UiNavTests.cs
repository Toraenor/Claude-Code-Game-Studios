using NUnit.Framework;
using UnityEngine.UIElements;

/// <summary>Menu focus model (design/ux/alpha-player-flow.md, AC5): moves wrap, skip disabled rows, adjust and confirm work.</summary>
public class UiNavTests
{
    private UiNav _nav;
    private VisualElement _root;
    private int _a, _b, _c;
    private float _volume;

    [SetUp]
    public void SetUp()
    {
        _nav = new UiNav();
        _root = new VisualElement();
        _a = _b = _c = 0; _volume = 0.5f;
        _nav.AddButton(_root, "A", () => _a++);
        _nav.AddButton(_root, "B", () => _b++);
        _nav.AddButton(_root, "C", () => _c++);
        _nav.FocusFirst();
    }

    [Test]
    public void FocusStartsOnTheFirstRow() => Assert.AreEqual(0, _nav.Index);

    [Test]
    public void Move_WrapsAtBothEnds()
    {
        _nav.Move(-1);
        Assert.AreEqual(2, _nav.Index);
        _nav.Move(1);
        Assert.AreEqual(0, _nav.Index);
    }

    [Test]
    public void Move_SkipsDisabledRows()
    {
        _nav.Items[1].SetEnabled(false);
        _nav.Move(1);
        Assert.AreEqual(2, _nav.Index);
    }

    [Test]
    public void Confirm_RunsTheFocusedRowOnly()
    {
        _nav.Move(1);
        _nav.ConfirmFocused();
        Assert.AreEqual(new[] { 0, 1, 0 }, new[] { _a, _b, _c });
    }

    [Test]
    public void Confirm_IgnoresDisabledRows()
    {
        _nav.Items[0].SetEnabled(false);
        _nav.ConfirmFocused();
        Assert.AreEqual(0, _a);
    }

    [Test]
    public void Slider_AdjustsInSteps_AndClamps()
    {
        UiItem slider = _nav.AddSlider(_root, "Vol", () => _volume, v => _volume = v, 10);
        _nav.SetIndex(3, false);
        _nav.AdjustFocused(1);
        Assert.AreEqual(0.6f, _volume, 1e-4f);
        for (int i = 0; i < 20; i++) _nav.AdjustFocused(1);
        Assert.AreEqual(1f, _volume, 1e-4f);
        Assert.AreEqual("100%", slider.ValueText);
    }

    [Test]
    public void Toggle_FlipsOnConfirm()
    {
        bool on = false;
        _nav.AddToggle(_root, "T", () => on, v => on = v);
        _nav.SetIndex(3, false);
        _nav.ConfirmFocused();
        Assert.IsTrue(on);
    }

    [Test]
    public void Cancel_CallsBack_OrDoesNothingWithout()
    {
        int back = 0;
        _nav.Cancel();   // no Back set: ignored
        _nav.Back = () => back++;
        _nav.Cancel();
        Assert.AreEqual(1, back);
    }

    [Test]
    public void Hit_ReturnsMinusOneOutsideEveryRow() => Assert.AreEqual(-1, _nav.Hit(new UnityEngine.Vector2(-5000f, -5000f)));
}
