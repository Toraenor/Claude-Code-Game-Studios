// PROTOTYPE - NOT FOR PRODUCTION
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Builds BurgerGrillTest.unity: a copy of the Game scene with the grill in place of the pepperoni bin, the patty crate
/// in place of the mushroom bin, and its own copies of the tuning. The scene and both prefabs are rebuilt each time;
/// the tuning assets are kept. Nothing outside this folder changes except the build's scene list.
/// Command line: -executeMethod BurgerGrillSceneBuilder.Build
/// </summary>
public static class BurgerGrillSceneBuilder
{
    private const string Folder = "Assets/Prototypes/BurgerGrill/";
    private const string ScenePath = Folder + "BurgerGrillTest.unity";
    private const string PrefabPath = Folder + "BurgerGrill.prefab";
    private const string CratePath = Folder + "PattyCrate.prefab";
    private static readonly Vector3 Size = new Vector3(0.44f, 0.75f, 0.5f);   // one bin

    [MenuItem("PizzaRush/Prototypes/Build Burger Grill Scene")]
    public static void Build()
    {
        EnsureTuning();
        BuildCrate();
        BuildGrill();
        AssetDatabase.SaveAssets();

        AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset("Assets/Scenes/Game.unity", ScenePath)) { Fail("could not copy Game.unity"); return; }
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        CityBuilder city = Object.FindAnyObjectByType<CityBuilder>();
        DeliveryRun run = Object.FindAnyObjectByType<DeliveryRun>();
        Kitchen kitchen = Object.FindAnyObjectByType<Kitchen>();
        TruckController truck = Object.FindAnyObjectByType<TruckController>();
        if (city == null || run == null || kitchen == null || truck == null) { Fail("the Game scene has no city, delivery run, kitchen or truck"); return; }

        CityTuning cityTuning = Load<CityTuning>("BurgerCityTuning");
        Set(city, "_tuning", cityTuning);
        Set(run, "_tuning", Load<DeliveryTuning>("BurgerDeliveryTuning"));
        Set(kitchen, "_tuning", Load<KitchenTuning>("BurgerKitchenTuning"));
        // Story 020: the kitchen's stations stand in a layout. Here the Naples layout is placed in the scene, under the
        // kitchen (which then uses it instead of its tuning's link), and two of its bins are swapped for the grill and the crate
        KitchenTuning kitchenTuning = Load<KitchenTuning>("BurgerKitchenTuning");
        if (kitchenTuning.layout == null) { Fail("BurgerKitchenTuning links no layout"); return; }
        GameObject layout = (GameObject)PrefabUtility.InstantiatePrefab(kitchenTuning.layout.gameObject, kitchen.transform);
        GameObject grill = Replace(layout.transform, "BinPepperoni", PrefabPath);
        GameObject crate = Replace(layout.transform, "BinMushrooms", CratePath);
        Set(grill.GetComponent<BurgerGrill>(), "_crate", crate.GetComponent<KitchenStation>());
        // The prototype plays its own tuning: the game's shift loader (story 019) would give the city, the kitchen and the run
        // the Naples shift's values instead (no speed bumps, the Naples recipes)
        ShiftLoader loader = Object.FindAnyObjectByType<ShiftLoader>();
        if (loader != null) loader.gameObject.SetActive(false);
        Camera cookCamera = truck.GetComponentInChildren<Camera>();
        Set(grill.GetComponent<BurgerGrill>(), "_camera", cookCamera);
        if (cookCamera == null) { Fail("no cook camera on the truck"); return; }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) { Fail("could not save the scene"); return; }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("BurgerGrillSceneBuilder: built " + ScenePath);
    }

    // Last child: the kitchen takes its first Counter as the one pizzas are made on
    private static GameObject Replace(Transform layout, string bin, string prefab)
    {
        Transform old = layout.Find(bin);
        old.gameObject.SetActive(false);
        GameObject station = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), layout.gameObject.scene);
        station.transform.SetParent(layout, false);
        station.transform.SetAsLastSibling();
        station.transform.localPosition = old.localPosition;
        return station;
    }

    private static void Fail(string why)
    {
        Debug.LogError("BurgerGrillSceneBuilder: " + why);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }

    /// <summary>
    /// Copies of the game's values, made once, so they can be tuned here without touching the game. Also links the
    /// patty's ingredient on a grill tuning made before ingredients were assets (story 020).
    /// Command line: -executeMethod BurgerGrillSceneBuilder.EnsureTuning.
    /// </summary>
    public static void EnsureTuning()
    {
        Copy<CityTuning>("CityTuning", "BurgerCityTuning", t => { t.hazardChance = 0.7f; t.speedBumpWeight = 6f; });
        Copy<DeliveryTuning>("DeliveryTuning", "BurgerDeliveryTuning", t => { });
        // Story 020: ingredients are assets; a patty stands for pepperoni
        IngredientDefinition Ingredient(string name) => AssetDatabase.LoadAssetAtPath<IngredientDefinition>("Assets/Data/Ingredients/" + name + ".asset");
        IngredientDefinition sauce = Ingredient("Sauce"), cheese = Ingredient("Cheese"), patty = Ingredient("Pepperoni");
        Copy<KitchenTuning>("KitchenTuning", "BurgerKitchenTuning", t => t.recipes = new List<Recipe>
        {
            new Recipe { name = "Pizzaburger", toppings = new[] { sauce, cheese, patty } },
            new Recipe { name = "No-Sauce", toppings = new[] { cheese, patty } },
            new Recipe { name = "No-Cheese", toppings = new[] { sauce, patty } },
        });
        if (Load<BurgerGrillTuning>("BurgerGrillTuning") == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BurgerGrillTuning>(), Folder + "BurgerGrillTuning.asset");
        // Update step (story 020): a kitchen copy made before layouts links the game's kitchen layout
        KitchenTuning burgerKitchen = Load<KitchenTuning>("BurgerKitchenTuning");
        if (burgerKitchen.layout == null)
        {
            burgerKitchen.layout = AssetDatabase.LoadAssetAtPath<KitchenTuning>("Assets/Data/KitchenTuning.asset").layout;
            EditorUtility.SetDirty(burgerKitchen);
        }
        // Update step (story 020): a grill tuning made before ingredients were assets gets its patty linked
        BurgerGrillTuning grill = Load<BurgerGrillTuning>("BurgerGrillTuning");
        if (grill.patty == null)
        {
            grill.patty = patty;
            EditorUtility.SetDirty(grill);
        }
        AssetDatabase.SaveAssets();
    }

    private static void Copy<T>(string source, string name, System.Action<T> change) where T : ScriptableObject
    {
        if (Load<T>(name) != null) return;
        AssetDatabase.CopyAsset("Assets/Data/" + source + ".asset", Folder + name + ".asset");
        T copy = Load<T>(name);
        change(copy);
        EditorUtility.SetDirty(copy);
    }

    private static T Load<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Folder + name + ".asset");

    // A solid block the size of a bin. Counter is the kind the kitchen has no action of its own for.
    private static GameObject Station(string name)
    {
        GameObject root = new GameObject(name);
        SerializedObject so = new SerializedObject(root.AddComponent<KitchenStation>());
        so.FindProperty("_kind").intValue = (int)StationKind.Counter;
        so.FindProperty("_size").vector3Value = Size;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // Two discs, one per side: child 0 is underneath at rest
    private static Transform Patty(string name, Transform parent, Vector3 position)
    {
        Transform patty = new GameObject(name).transform;
        patty.SetParent(parent, false);
        patty.localPosition = position;
        Part("Side0", PrimitiveType.Cylinder, patty, "KitchenItem", new Vector3(0f, -0.013f, 0f), new Vector3(0.19f, 0.013f, 0.19f));
        Part("Side1", PrimitiveType.Cylinder, patty, "KitchenItem", new Vector3(0f, 0.013f, 0f), new Vector3(0.19f, 0.013f, 0.19f));
        return patty;
    }

    private static void BuildCrate()
    {
        GameObject root = Station("PattyCrate");
        Part("Crate", PrimitiveType.Cube, root.transform, "KitchenWood", new Vector3(0f, Size.y / 2f, 0f), Size);
        Part("Tray", PrimitiveType.Cube, root.transform, "CounterTop", new Vector3(0f, Size.y, 0f), new Vector3(Size.x - 0.06f, 0.03f, Size.z - 0.06f));
        for (int i = 0; i < 8; i++)
            Patty("Patty" + i, root.transform, new Vector3((i & 1) * 0.196f - 0.098f, Size.y + 0.041f + (i >> 2) * 0.054f, (i >> 1 & 1) * 0.21f - 0.105f));
        PrefabUtility.SaveAsPrefabAsset(root, CratePath);
        Object.DestroyImmediate(root);
    }

    private static void BuildGrill()
    {
        GameObject root = Station("BurgerGrill");
        Part("Body", PrimitiveType.Cube, root.transform, "OvenBody", new Vector3(0f, Size.y / 2f - 0.02f, 0f), new Vector3(Size.x, Size.y - 0.04f, Size.z));
        Part("Plate", PrimitiveType.Cube, root.transform, "KitchenSteel", new Vector3(0f, Size.y - 0.02f, 0f), new Vector3(Size.x - 0.04f, 0.04f, Size.z - 0.04f));
        Transform[] patties = new Transform[4];
        for (int i = 0; i < patties.Length; i++)
            patties[i] = Patty("Patty" + i, root.transform, new Vector3((i & 1) * 0.196f - 0.098f, Size.y + 0.03f, (i >> 1) * 0.23f - 0.115f));

        PattyStacks stacks = root.AddComponent<PattyStacks>();
        Set(stacks, "_pattyModel", patties[0]);
        BurgerGrill grill = root.AddComponent<BurgerGrill>();
        Set(grill, "_tuning", Load<BurgerGrillTuning>("BurgerGrillTuning"));
        Set(grill, "_actAction", AssetDatabase.LoadAllAssetsAtPath("Assets/Input/PizzaRushControls.inputactions").OfType<InputActionReference>()
            .First(a => a.action != null && a.action.actionMap.name == "Cook" && a.action.name == "Act"));
        SerializedObject list = new SerializedObject(grill);
        SerializedProperty array = list.FindProperty("_patties");
        array.arraySize = patties.Length;
        for (int i = 0; i < patties.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = patties[i];
        list.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void Part(string name, PrimitiveType type, Transform parent, string material, Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + material + ".mat");
    }

    private static void Set(Object target, string property, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
