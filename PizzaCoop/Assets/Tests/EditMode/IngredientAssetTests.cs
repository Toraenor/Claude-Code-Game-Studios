using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Story 020, first step: ingredients are assets. Guards the one-time conversion of what was saved with the old
/// Ingredient enum (KitchenSceneBuilder.ConvertIngredients): the Naples recipes and the kitchen's bins hold the same
/// ingredients as before, and every ingredient asset is complete and has its own id.
/// </summary>
public class IngredientAssetTests
{
    private const string TuningPath = "Assets/Data/KitchenTuning.asset";
    // Story 020: the bins stand in the Naples layout
    private const string KitchenPath = "Assets/Prefabs/Layouts/NaplesLayout.prefab";
    private const string PizzaPath = "Assets/Prefabs/KitchenPizza.prefab";

    private static IngredientDefinition[] All() => AssetDatabase.FindAssets("t:IngredientDefinition")
        .Select(g => AssetDatabase.LoadAssetAtPath<IngredientDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

    [Test]
    public void IngredientAssets_EachHaveAUniqueId()
    {
        IngredientDefinition[] all = All();
        Assert.GreaterOrEqual(all.Length, 5);
        Assert.IsTrue(all.All(i => !string.IsNullOrWhiteSpace(i.id)), "every ingredient has an id");
        Assert.AreEqual(all.Length, all.Select(i => i.id).Distinct().Count(), "ids are unique");
    }

    [Test]
    public void IngredientAssets_HaveANameALooseLook_AndToppingsAPizzaLook()
    {
        foreach (IngredientDefinition i in All())
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(i.displayName), i.id + " has a name");
            Assert.IsNotNull(i.looseLook, i.id + " has a loose look");
            Assert.IsTrue(i.isBase || i.pizzaLook != null, i.id + " has a look on the pizza");
        }
        Assert.AreEqual(1, All().Count(i => i.isBase), "one base: dough");
    }

    [Test]
    public void EveryTopping_HasAnIcon_AndSlicedMushroomsHaveTheirOwn()
    {
        foreach (IngredientDefinition i in All().Where(i => !i.isBase)) Assert.IsNotNull(i.icon, i.id + " has an icon for the tickets");
        IngredientDefinition mushrooms = All().Single(i => i.id == "mushrooms"), sliced = All().Single(i => i.id == "sliced-mushrooms");
        Assert.AreNotSame(mushrooms.icon, sliced.icon);
        Assert.AreEqual(1, All().Select(i => i.icon).Where(s => s != null).Count(s => s == sliced.icon), "no other ingredient shares it");
    }

    [Test]
    public void NaplesRecipes_AfterConversion_HoldTheSameIngredients()
    {
        KitchenTuning tuning = AssetDatabase.LoadAssetAtPath<KitchenTuning>(TuningPath);
        string[] expected = { "Margherita: sauce cheese", "Pepperoni: sauce cheese pepperoni", "Funghi: sauce cheese mushrooms", "Bianca: cheese mushrooms" };
        CollectionAssert.AreEqual(expected, tuning.recipes.Select(r => r.name + ": " + string.Join(" ", r.toppings.Select(t => t.id))).ToArray());
    }

    [Test]
    public void KitchenBins_AfterConversion_HoldTheIngredientTheyAreNamedFor()
    {
        KitchenStation[] bins = AssetDatabase.LoadAssetAtPath<GameObject>(KitchenPath).GetComponentsInChildren<KitchenStation>()
            .Where(s => s.Kind == StationKind.Bin).ToArray();
        CollectionAssert.AreEquivalent(new[] { "dough", "sauce", "cheese", "pepperoni", "mushrooms" }, bins.Select(b => b.Ingredient.id).ToArray());
        foreach (KitchenStation bin in bins) Assert.AreEqual("Bin" + bin.Ingredient.displayName, bin.name);
    }

    [Test]
    public void PizzaPrefab_AfterConversion_HasNoToppingFoundByName()
    {
        Transform pizza = AssetDatabase.LoadAssetAtPath<GameObject>(PizzaPath).transform;
        Assert.IsNotNull(pizza.Find("Base"));
        foreach (IngredientDefinition i in All()) Assert.IsNull(pizza.Find(i.displayName), i.displayName + " is placed from its own look now");
    }
}
