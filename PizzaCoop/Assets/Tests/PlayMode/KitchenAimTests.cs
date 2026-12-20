using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

/// <summary>
/// The user's report of 2026-12-20: standing at the cheese crate offered "Take Sauce", because the first crate in the
/// list within reach won, not the one the cook stood at or faced. Now the thing nearest a point just in front of the
/// cook wins. Each crate's lid shows its ingredient's ticket icon (2026-12-20). In the Game scene's real kitchen.
/// </summary>
public class KitchenAimTests : RunFixture
{
    // Gap between a station's front edge and the cook's centre, in front of it
    private const float Standoff = 0.3f;

    private KitchenStation[] Bins => Kitchen.Stations.Where(s => s.Kind == StationKind.Bin).ToArray();

    // A spot in front of a station's middle, on the aisle side
    private Vector2 InFrontOf(KitchenStation station)
    {
        Rect r = station.Footprint;
        bool left = r.center.x < Kitchen.Floor.center.x;
        return new Vector2(left ? r.xMax + Standoff : r.xMin - Standoff, r.center.y);
    }

    [UnityTest]
    public IEnumerator EveryBin_StandingInFrontOfIt_OffersItsOwnIngredient()
    {
        yield return StartRun();
        Assert.Greater(Bins.Length, 1, "the kitchen has crates side by side");

        foreach (KitchenStation bin in Bins)
        {
            KitchenAction? action = Kitchen.Plan(InFrontOf(bin));
            Assert.AreEqual("Take " + bin.Ingredient.displayName, action?.Label, "in front of the " + bin.name);
            Assert.AreEqual(bin.transform, action?.Target, "the " + bin.name + " is what gets highlighted");
        }
    }

    [UnityTest]
    public IEnumerator EveryBin_ShowsItsIngredientsTicketIconOnItsLid()
    {
        yield return StartRun();

        foreach (KitchenStation bin in Bins)
        {
            Renderer lid = bin.LidIcon;
            Assert.IsNotNull(lid, "the " + bin.name + " has a lid picture");
            Assert.IsTrue(lid.enabled, "the " + bin.name + "'s picture is shown");
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            lid.GetPropertyBlock(block);
            Assert.AreEqual(bin.Ingredient.icon.texture, block.GetTexture("_BaseMap"), "the " + bin.name + " shows the icon of its ingredient");
        }
    }

    // Two crates side by side on the same wall, in order along it
    private (KitchenStation first, KitchenStation second) Neighbours()
    {
        KitchenStation[] bins = Bins;
        bool left = bins[0].Footprint.center.x < Kitchen.Floor.center.x;
        KitchenStation[] row = bins.Where(b => (b.Footprint.center.x < Kitchen.Floor.center.x) == left).OrderBy(b => b.Footprint.center.y).ToArray();
        Assert.Greater(row.Length, 1, "two crates stand on the same wall");
        return (row[0], row[1]);
    }

    // From the cook towards the middle of a station
    private static Vector2 Towards(Vector2 cook, KitchenStation station) => (station.Footprint.center - cook).normalized;

    [UnityTest]
    public IEnumerator BetweenTwoBins_FacingOne_OffersTheOneFaced()
    {
        yield return StartRun();
        (KitchenStation first, KitchenStation second) = Neighbours();
        Vector2 cook = (InFrontOf(first) + InFrontOf(second)) / 2f;

        Assert.AreEqual("Take " + first.Ingredient.displayName, Kitchen.Plan(cook, Towards(cook, first))?.Label);
        Assert.AreEqual("Take " + second.Ingredient.displayName, Kitchen.Plan(cook, Towards(cook, second))?.Label);
    }

    [UnityTest]
    public IEnumerator InFrontOfABin_FacingAlongTheAisle_StillOffersThatBin()
    {
        yield return StartRun();
        (KitchenStation first, KitchenStation second) = Neighbours();

        // Turned towards the neighbour while standing at one crate: the crate stood at keeps the button
        Assert.AreEqual("Take " + first.Ingredient.displayName, Kitchen.Plan(InFrontOf(first), Vector2.up)?.Label);
        Assert.AreEqual("Take " + second.Ingredient.displayName, Kitchen.Plan(InFrontOf(second), Vector2.down)?.Label);
    }

    // Puts the cook at a spot, then walks them a moment with the given keys so they turn the way they walk
    private IEnumerator StandThenStep(Vector2 spot, params KeyControl[] keys)
    {
        Transform cook = Kitchen.Cook.transform;
        cook.localPosition = new Vector3(spot.x, cook.localPosition.y, spot.y);
        foreach (KeyControl key in keys) Press(key);
        yield return new WaitForSeconds(0.1f);
        foreach (KeyControl key in keys) Release(key);
        yield return new WaitForSeconds(0.6f);
    }

    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("AIM_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no AIM_SHOTS folder");
        yield return StartRun();
        KitchenStation cheese = Bins.Single(b => b.Ingredient.id == "cheese");
        bool left = cheese.Footprint.center.x < Kitchen.Floor.center.x;
        KeyControl toWall = left ? Kb.aKey : Kb.dKey;

        // The user's case: at the cheese crate, facing it
        yield return StandThenStep(InFrontOf(cheese), toWall);
        Assert.AreEqual("Take Cheese", Kitchen.Cook.Current?.Label);
        Assert.AreEqual(cheese.transform, Kitchen.Cook.Highlighted, "the cheese crate glows");
        yield return Shot(folder, "01-at-the-cheese");

        // Half-way to the crate beside it, turned towards the cheese
        KitchenStation beside = Bins.Where(b => b != cheese && (b.Footprint.center.x < Kitchen.Floor.center.x) == left)
            .OrderBy(b => Mathf.Abs(b.Footprint.center.y - cheese.Footprint.center.y)).First();
        Vector2 between = (InFrontOf(cheese) + InFrontOf(beside)) / 2f;
        yield return StandThenStep(between, toWall, cheese.Footprint.center.y > between.y ? Kb.wKey : Kb.sKey);
        Assert.AreEqual("Take Cheese", Kitchen.Cook.Current?.Label, "between the cheese and the " + beside.name + ", turned to the cheese");
        Assert.AreEqual(cheese.transform, Kitchen.Cook.Highlighted);
        yield return Shot(folder, "02-between-turned-to-the-cheese");

        // Dough in hand at the counter: the counter glows
        KitchenStation counter = Kitchen.Stations.First(st => st.Kind == StationKind.Counter);
        ((IKitchenHost)Kitchen).PutInHands(KitchenItem.FromBin(Bins.Single(b => b.Ingredient.isBase).Ingredient));
        yield return StandThenStep(InFrontOf(counter), counter.Footprint.center.x < Kitchen.Floor.center.x ? Kb.aKey : Kb.dKey);
        Assert.AreEqual("Roll out the dough", Kitchen.Cook.Current?.Label);
        Assert.AreEqual(counter.transform, Kitchen.Cook.Highlighted, "the counter glows");
        yield return Shot(folder, "03-dough-in-hand-at-the-counter");
    }
}
