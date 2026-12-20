using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Story 020: the machine contract on the cutting board (load, progress, finish, take, jolt) and a recipe with a prepared
/// ingredient. The board runs against a kitchen of its own, without a scene; presses come from its tuning.
/// </summary>
public class CuttingBoardTests
{
    private const int Seed = 7;

    private TestKitchenHost _kitchen;
    private CuttingBoardTuning _tuning;
    private IngredientDefinition _mushrooms, _sliced, _cheese;
    private CuttingBoard _board;

    private static IngredientDefinition Ingredient(string id, IngredientDefinition madeFrom = null)
    {
        IngredientDefinition ingredient = ScriptableObject.CreateInstance<IngredientDefinition>();
        ingredient.id = ingredient.displayName = id;
        ingredient.madeFrom = madeFrom;
        return ingredient;
    }

    [SetUp]
    public void SetUp()
    {
        _kitchen = new TestKitchenHost();
        _tuning = ScriptableObject.CreateInstance<CuttingBoardTuning>();
        _mushrooms = Ingredient("mushrooms");
        _sliced = Ingredient("sliced", _mushrooms);
        _cheese = Ingredient("cheese");
        _board = new GameObject("CuttingBoard").AddComponent<CuttingBoard>();
        SerializedObject so = new SerializedObject(_board);
        so.FindProperty("_tuning").objectReferenceValue = _tuning;
        SerializedProperty products = so.FindProperty("_products");
        products.arraySize = 1;
        products.GetArrayElementAtIndex(0).objectReferenceValue = _sliced;
        so.ApplyModifiedPropertiesWithoutUndo();
        _board.Attach(_kitchen);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_board.gameObject);
        foreach (Object o in new Object[] { _tuning, _mushrooms, _sliced, _cheese }) Object.DestroyImmediate(o);
        _kitchen.Destroy();
    }

    private void Do(KitchenItem held, string label)
    {
        KitchenAction? offer = _board.Offer(held);
        Assert.AreEqual(label, offer?.Label);
        Assert.IsNotNull(offer.Value.Run, label + " does something");
        offer.Value.Run();
    }

    private void PutMushrooms()
    {
        _kitchen.Held = KitchenItem.FromBin(_mushrooms);
        Do(_kitchen.Held, "Put it on the board");
    }

    // The steering push of a hard turn (m/s^2), above the tuning's threshold, over one step
    private KitchenPush Turn(float strength) =>
        new KitchenPush(new Vector3(strength * Time.fixedDeltaTime, 0f, 0f), strength, Time.fixedDeltaTime);

    [Test]
    public void Offer_MushroomsInHands_PutsThemOnTheBoard()
    {
        PutMushrooms();
        Assert.IsNull(_kitchen.Held);
        Assert.AreSame(_mushrooms, _board.Holding.Ingredient);
        Assert.AreEqual(0f, _board.Progress);
    }

    [Test]
    public void Offer_CheeseInHands_OrAnEmptyBoardWithEmptyHands_OffersNothing()
    {
        Assert.IsNull(_board.Offer(KitchenItem.FromBin(_cheese)));
        Assert.IsNull(_board.Offer(null));
    }

    [Test]
    public void Slice_AsOftenAsTheTuningSays_MakesSlices()
    {
        PutMushrooms();
        for (int i = 1; i < _tuning.presses; i++)
        {
            Do(null, "Slice");
            Assert.AreEqual((float)i / _tuning.presses, _board.Progress, 1e-4f);
            Assert.AreSame(_mushrooms, _board.Holding.Ingredient, "not sliced yet");
        }
        Do(null, "Slice");
        Assert.AreSame(_sliced, _board.Holding.Ingredient);
        Assert.AreEqual(1f, _board.Progress);
        CollectionAssert.AreEqual(new[] { _sliced }, _board.Makes);
    }

    [Test]
    public void Take_TheSlices_PutsThemInHands_AndEmptiesTheBoard()
    {
        PutMushrooms();
        for (int i = 0; i < _tuning.presses; i++) Do(null, "Slice");
        Do(null, "Take sliced");
        Assert.AreSame(_sliced, _kitchen.Held.Ingredient);
        Assert.IsNull(_board.Holding);
        Assert.AreEqual(0, _board.Knockable);
    }

    [Test]
    public void WalkingAway_KeepsTheProgress()
    {
        PutMushrooms();
        Do(null, "Slice");
        _board.Tick(30f);
        Assert.AreEqual(1, _board.Presses);
        Assert.AreEqual("Slice", _board.Offer(null)?.Label);
    }

    [Test]
    public void Feel_AGentleTurn_ChangesNothing()
    {
        PutMushrooms();
        Do(null, "Slice");
        _board.Feel(Turn(_tuning.slidePush * 0.5f));
        Assert.AreEqual(Vector2.zero, _board.Offset);
        Assert.IsFalse(_board.Interrupted);
    }

    [Test]
    public void Feel_AHardTurn_SlidesTheItem_AndInterruptsTheSlicing_KeepingThePresses()
    {
        PutMushrooms();
        Do(null, "Slice");

        _board.Feel(Turn(_tuning.slidePush * 3f));

        Assert.Greater(_board.Offset.x, 0f, "slid with the push");
        Assert.IsTrue(_board.Interrupted);
        KitchenAction? offer = _board.Offer(null);
        Assert.AreEqual("Wait, it slid", offer?.Label);
        Assert.IsNull(offer.Value.Run, "no slicing while it slides");
        Assert.AreEqual(1, _board.Presses, "the presses made are kept");
        Assert.AreSame(_mushrooms, _board.Holding.Ingredient, "a turn never knocks it off");

        _board.Tick(_tuning.steadySeconds);
        Assert.AreEqual("Slice", _board.Offer(null)?.Label);
    }

    [Test]
    public void KnockOne_AHit_LosesTheItemOutOfTheWindow_AndTheProgress()
    {
        PutMushrooms();
        Do(null, "Slice");
        KitchenItem item = _board.Holding;
        Assert.AreEqual(1, _board.Knockable);

        _board.KnockOne(Vector3.zero, new System.Random(Seed));

        Assert.IsNull(_board.Holding);
        Assert.AreEqual(0, _board.Presses);
        CollectionAssert.AreEqual(new[] { item }, _kitchen.Lost);
        CollectionAssert.Contains(_kitchen.Messages, "Out of the window!");
    }

    [Test]
    public void Recipe_WithAPreparedIngredient_MatchesTheSlicesOnly()
    {
        Recipe recipe = new Recipe { name = "Funghi Tagliati", toppings = new[] { _cheese, _sliced } };
        Assert.IsTrue(recipe.Matches(new[] { _sliced, _cheese }));
        Assert.IsFalse(recipe.Matches(new[] { _cheese, _mushrooms }), "whole mushrooms are not slices");
    }
}
