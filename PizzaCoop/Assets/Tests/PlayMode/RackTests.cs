using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

/// <summary>
/// The user's request of 2026-12-20: the boxed pizzas in the rack can be seen and counted. The rack is a low table
/// with its boxes in two piles on top; a box taken from the bottom lets the one above drop; a badge over the rack
/// counts the boxes, hidden when there are none and red when the rack is full. In the Game scene's real kitchen.
/// </summary>
public class RackTests : RunFixture
{
    // Gap between the rack's front edge and the cook's centre, in front of it
    private const float Standoff = 0.3f;
    private const float Tolerance = 0.005f;
    private static readonly Color FullColor = new Color(0.847f, 0.251f, 0.18f);

    // A spot in front of the rack's middle, on the aisle side
    private Vector2 AtRack()
    {
        Rect r = Kitchen.Rack.Footprint;
        bool left = r.center.x < Kitchen.Floor.center.x;
        return new Vector2(left ? r.xMax + Standoff : r.xMin - Standoff, r.center.y);
    }

    // The cook puts a box for an open order back in the rack, as after taking it out
    private KitchenItem PutBoxInRack(int open)
    {
        int order = Kitchen.Orders.Open[open];
        KitchenItem box = KitchenItem.NewBox(order, Kitchen.Orders.Orders[order].Recipe.toppings);
        ((IKitchenHost)Kitchen).PutInHands(box);
        Act("Put back in the rack", AtRack());
        return box;
    }

    private Vector3 Drawn(KitchenItem box)
    {
        Transform visual = Kitchen.VisualOf(box);
        Assert.IsNotNull(visual, "the box is drawn");
        return visual.localPosition;
    }

    private static Label Count(string text) =>
        Object.FindFirstObjectByType<CookPrompt>().GetComponent<UIDocument>().rootVisualElement.Query<Label>().Where(l => l.text == text && Shown(l)).First();

    [UnityTest]
    public IEnumerator BoxesInTheRack_LieOnItsTop_InTwoPiles()
    {
        yield return StartRun();
        KitchenItem[] boxes = { PutBoxInRack(0), PutBoxInRack(1), PutBoxInRack(2) };
        yield return null;

        float top = Kitchen.Rack.Height;
        foreach (KitchenItem box in boxes) Assert.GreaterOrEqual(Drawn(box).y, top - Tolerance, "on the rack's top, where the cook's camera sees it");
        Assert.AreEqual(2, boxes.Select(b => new Vector2(Drawn(b).x, Drawn(b).z)).Distinct().Count(), "two piles");
        Assert.Greater(Drawn(boxes[2]).y, Drawn(boxes[0]).y + Tolerance, "the third box lies on the first");
    }

    [UnityTest]
    public IEnumerator TakingTheBottomBox_LetsTheBoxAboveDrop()
    {
        yield return StartRun();
        KitchenItem bottom = PutBoxInRack(0), other = PutBoxInRack(1), above = PutBoxInRack(2);
        yield return null;
        Assert.Greater(Drawn(above).y, Drawn(bottom).y + Tolerance);

        Assert.AreEqual(HandOver.Delivered, Kitchen.TryDeliver(Kitchen.Orders.Open[0], out _));
        yield return null;

        Assert.IsNull(Kitchen.VisualOf(bottom), "the bottom box left");
        Assert.AreEqual(Drawn(other).y, Drawn(above).y, Tolerance, "the box above dropped to the bottom of its pile");
    }

    [UnityTest]
    public IEnumerator Badge_CountsTheBoxes_HiddenWhenEmpty_RedWhenFull()
    {
        yield return StartRun();
        yield return null;
        Assert.IsFalse(Texts<CookPrompt>().Contains("0"), "no badge on an empty rack");

        PutBoxInRack(0);
        yield return null;
        Assert.Contains("1", Texts<CookPrompt>(), "one box");
        Assert.AreNotEqual(FullColor, Count("1").style.color.value, "not full");

        int slots = Kitchen.Rack.Slots.Length;
        for (int i = 1; i < slots; i++) PutBoxInRack(0);
        yield return null;
        Assert.AreEqual(slots, Kitchen.BoxesInRack);
        Assert.AreEqual(FullColor, Count(slots.ToString()).style.color.value, "red when full");
    }

    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("RACK_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no RACK_SHOTS folder");
        yield return StartRun();
        yield return new WaitForSeconds(1.5f);

        PutBoxInRack(0);
        PutBoxInRack(1);
        PutBoxInRack(2);
        yield return new WaitForSeconds(0.3f);
        yield return Shot(folder, "01-three-boxes-in-the-rack");

        for (int i = Kitchen.BoxesInRack; i < Kitchen.Rack.Slots.Length; i++) PutBoxInRack(0);
        yield return new WaitForSeconds(0.3f);
        yield return Shot(folder, "02-rack-full");
    }
}
