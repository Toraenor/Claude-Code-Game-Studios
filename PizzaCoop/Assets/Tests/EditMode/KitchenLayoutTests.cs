using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Story 020: kitchen layouts are prefabs linked from the kitchen tuning. Every recipe can be made in its layout, a
/// layout missing a required station says which, and the Naples layout stands where the kitchen's stations stood.
/// </summary>
public class KitchenLayoutTests
{
    private const string NaplesLayoutPath = "Assets/Prefabs/Layouts/NaplesLayout.prefab";

    private static KitchenTuning[] AllTunings() => AssetDatabase.FindAssets("t:KitchenTuning")
        .Select(g => AssetDatabase.LoadAssetAtPath<KitchenTuning>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

    private static GameObject LayoutWith(params StationKind[] kinds)
    {
        GameObject root = new GameObject("TestLayout");
        root.AddComponent<KitchenLayout>();
        foreach (StationKind kind in kinds)
        {
            GameObject go = new GameObject(kind.ToString());
            go.transform.SetParent(root.transform, false);
            SerializedObject station = new SerializedObject(go.AddComponent<KitchenStation>());
            station.FindProperty("_kind").intValue = (int)kind;
            station.ApplyModifiedPropertiesWithoutUndo();
        }
        return root;
    }

    [Test]
    public void EveryRecipe_OfEveryKitchenTuning_CanBeMadeInItsLayout()
    {
        foreach (KitchenTuning tuning in AllTunings())
        {
            Assert.IsNotNull(tuning.layout, tuning.name + " links a layout");
            IngredientDefinition[] supplies = tuning.layout.Supplies.ToArray();
            Assert.IsTrue(supplies.Any(i => i.isBase), tuning.name + ": its layout gives a base (dough)");
            foreach (Recipe recipe in tuning.recipes)
                foreach (IngredientDefinition topping in recipe.toppings)
                    CollectionAssert.Contains(supplies, topping, tuning.name + ": " + recipe.name + " needs " + topping.id + ", which no bin or machine of " + tuning.layout.name + " gives");
        }
    }

    [Test]
    public void Layout_MissingTrashAndRack_SaysWhich()
    {
        GameObject layout = LayoutWith(StationKind.Bin, StationKind.Counter, StationKind.Machine);
        try
        {
            Assert.AreEqual("trash, rack", layout.GetComponent<KitchenLayout>().Missing());
        }
        finally
        {
            Object.DestroyImmediate(layout);
        }
    }

    [Test]
    public void Layout_WithCounterTrashAndRack_MissesNothing()
    {
        GameObject layout = LayoutWith(StationKind.Counter, StationKind.Trash, StationKind.Rack);
        try
        {
            Assert.IsNull(layout.GetComponent<KitchenLayout>().Missing());
        }
        finally
        {
            Object.DestroyImmediate(layout);
        }
    }

    [Test]
    public void NaplesLayout_HoldsTheKitchenStations_AtTheKitchenOrigin()
    {
        GameObject layout = AssetDatabase.LoadAssetAtPath<GameObject>(NaplesLayoutPath);
        Assert.IsNull(layout.GetComponent<KitchenLayout>().Missing());
        Assert.AreEqual(Vector3.zero, layout.transform.localPosition);
        Assert.AreEqual(Quaternion.identity, layout.transform.localRotation);
        CollectionAssert.AreEquivalent(new[] { "BinDough", "BinSauce", "BinCheese", "BinPepperoni", "BinMushrooms", "Oven", "Counter", "Rack", "Trash" },
            layout.GetComponentsInChildren<KitchenStation>().Select(s => s.name).ToArray());
        Assert.IsNotNull(layout.GetComponentInChildren<OvenMachine>());
        Assert.IsEmpty(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Kitchen.prefab").GetComponentsInChildren<KitchenStation>(true), "no station is left on the kitchen");
    }
}
