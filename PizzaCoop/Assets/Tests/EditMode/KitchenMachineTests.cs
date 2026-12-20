using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Story 020: the machine contract, on the oven. What it offers the cook (load, take, busy), what time does to it
/// (progress, ready, burnt), what it holds, and how it takes the truck's push (a turn does nothing, a hit throws the
/// pizza off its side). Runs the machine against a kitchen of its own, without a scene.
/// </summary>
public class KitchenMachineTests
{
    private const int Seed = 7;

    private TestKitchenHost _kitchen;
    private OvenMachine _oven;

    [SetUp]
    public void SetUp()
    {
        _kitchen = new TestKitchenHost();
        _oven = new GameObject("Oven").AddComponent<OvenMachine>();
        _oven.Attach(_kitchen);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_oven.gameObject);
        _kitchen.Destroy();
    }

    private KitchenItem Load()
    {
        KitchenItem pizza = KitchenItem.NewBase();
        _kitchen.Held = pizza;
        _oven.Offer(pizza).Value.Run();
        return pizza;
    }

    [Test]
    public void Offer_PizzaInHandsAtAnEmptyOven_BakesIt()
    {
        KitchenItem pizza = KitchenItem.NewBase();
        _kitchen.Held = pizza;

        KitchenAction? offer = _oven.Offer(pizza);
        Assert.AreEqual("Bake it", offer.Value.Label);
        offer.Value.Run();

        Assert.IsNull(_kitchen.Held);
        Assert.AreSame(pizza, _oven.Holding);
    }

    [Test]
    public void Tick_ToTheBakeTime_FillsTheProgressAndMakesItReady()
    {
        Load();
        _oven.Tick(_kitchen.Tuning.bakeTime * 0.5f);
        Assert.AreEqual(PizzaStage.Raw, _oven.Slot.Stage);
        Assert.AreEqual(_kitchen.Tuning.bakeTime * 0.5f / _kitchen.Tuning.burnTime, _oven.Slot.Progress, 1e-4f);

        _oven.Tick(_kitchen.Tuning.bakeTime * 0.5f);

        Assert.AreEqual(PizzaStage.Baked, _oven.Slot.Stage);
    }

    [Test]
    public void Tick_ToTheBurnTime_BurnsIt()
    {
        Load();
        _oven.Tick(_kitchen.Tuning.burnTime);
        Assert.AreEqual(PizzaStage.Burnt, _oven.Slot.Stage);
        Assert.AreEqual(1f, _oven.Slot.Progress);
    }

    [Test]
    public void Offer_EmptyHandsWithAPizzaInside_TakesItOff()
    {
        KitchenItem pizza = Load();
        _oven.Tick(_kitchen.Tuning.bakeTime);

        KitchenAction? offer = _oven.Offer(null);
        Assert.AreEqual("Take pizza off the oven", offer.Value.Label);
        offer.Value.Run();

        Assert.AreSame(pizza, _kitchen.Held);
        Assert.IsNull(_oven.Holding);
        Assert.AreEqual(_kitchen.Tuning.bakeTime, pizza.CookSeconds, 1e-4f, "the pizza keeps its cook time");
    }

    [Test]
    public void Offer_PizzaInHandsWhileBusy_IsAHintWithNoAction()
    {
        Load();
        KitchenAction? offer = _oven.Offer(KitchenItem.NewBase());
        Assert.AreEqual("Oven is busy", offer.Value.Label);
        Assert.IsNull(offer.Value.Run);
    }

    [Test]
    public void Offer_EmptyOvenWithEmptyHands_OrABoxInHands_OffersNothing()
    {
        Assert.IsNull(_oven.Offer(null));
        Assert.IsNull(_oven.Offer(KitchenItem.NewBox(0, new IngredientDefinition[0])));
    }

    [Test]
    public void Feel_ASteeringPush_LeavesThePizzaIn()
    {
        KitchenItem pizza = Load();
        _oven.Feel(new KitchenPush(new Vector3(3f, 0f, -3f), 60f, Time.fixedDeltaTime));
        Assert.AreSame(pizza, _oven.Holding);
        Assert.AreEqual(1, _oven.Knockable);
    }

    [Test]
    public void KnockOne_AHit_ThrowsThePizzaOffTheSide_AndSaysSo()
    {
        KitchenItem pizza = Load();

        _oven.KnockOne(Vector3.zero, new System.Random(Seed));

        Assert.IsNull(_oven.Holding);
        Assert.AreEqual(0, _oven.Knockable);
        LooseItem thrown = _kitchen.LooseItems[0];
        Assert.AreSame(pizza, thrown.Item);
        Assert.IsTrue(thrown.Knocked);
        Rect footprint = _oven.Station.Footprint;
        Assert.IsTrue(thrown.Position.x < footprint.xMin || thrown.Position.x > footprint.xMax, "off the oven's side");
        CollectionAssert.AreEqual(new[] { "It flew off the oven!" }, _kitchen.Messages);
    }
}
