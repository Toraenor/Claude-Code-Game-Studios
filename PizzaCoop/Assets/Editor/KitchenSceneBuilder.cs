using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the prefabs for story 003 (Kitchen with its stations and a nested Cook, the item visuals,
/// OrderBoard, CookPrompt, a stationary KitchenTestTruck), KitchenTuning.asset and the KitchenTest
/// scene, without hand-editing Unity YAML.
/// Menus: PizzaRush/Create Kitchen Prefabs, PizzaRush/Build Kitchen Test Scene.
/// Command line: -executeMethod KitchenSceneBuilder.BuildKitchenTestScene.
/// Each prefab and asset is created only when missing, so edits made to it in the editor are kept.
/// Layout: BINS, OVEN, COUNTER, RACK, TRASH and RACK_SLOTS of prototypes/pizza-rush-2/index.html,
/// whose truck-local z points backwards; here z is flipped so +z points to the cab, as on the Truck.
/// Story 005 adds KitchenPhysicsTuning.asset and a KitchenPhysics component on the Kitchen prefab; an existing
/// Kitchen prefab gets the component added (and its tuning linked when empty), nothing else of it is touched.
/// Story 020 adds the ingredient assets (Assets/Data/Ingredients) and one topping prefab per ingredient
/// (Assets/Prefabs/Toppings), and converts what was saved with the old Ingredient enum: see <see cref="ConvertIngredients"/>.
/// It also makes the oven an OvenMachine and moves the stations into Assets/Prefabs/Layouts/NaplesLayout.prefab, which
/// KitchenTuning.asset links; the Kitchen places it when the run starts.
/// </summary>
public static class KitchenSceneBuilder
{
    private const string TuningPath = "Assets/Data/KitchenTuning.asset";
    private const string PhysicsTuningPath = "Assets/Data/KitchenPhysicsTuning.asset";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string IngredientFolder = "Assets/Data/Ingredients/";
    private const string ToppingFolder = "Assets/Prefabs/Toppings/";
    private const string NaplesLayoutPath = "Assets/Prefabs/Layouts/NaplesLayout.prefab";
    // Story 020: the cutting board and its test layout, tuning and scene
    private const string MachineScenePath = "Assets/Scenes/MachineTest.unity";
    private const string TestLayoutPath = "Assets/Prefabs/Layouts/TestCuttingLayout.prefab";
    private const string CuttingBoardPath = "Assets/Prefabs/Machines/CuttingBoard.prefab";
    private const string BoardTuningPath = "Assets/Data/CuttingBoardTuning.asset";
    private const string TestTuningPath = "Assets/Data/CuttingTestKitchenTuning.asset";
    private const string SlicedPath = IngredientFolder + "SlicedMushrooms.asset";
    private const string LidMaterialPath = "Assets/Materials/BinLid.mat";
    private const string LidIconMaterialPath = "Assets/Materials/BinLidIcon.mat";
    // The art bible's Cream (#F6E8C8): kitchen surfaces; a plain lid for the ingredient's icon to stand on
    private static readonly Color LidColor = new Color(0.965f, 0.91f, 0.784f);
    // The low rack (2026-12-20): a table as high as the counter less a box, boxes piled on it in steps of a box (0.08 m) and a hair
    private const float LowRackHeight = 0.8f;
    private const float BoxStep = 0.085f;
    // Story 020: the ingredients of the old Ingredient enum, in its order (assets saved before stored them by this number)
    private static readonly (string Name, Color Color)[] FirstIngredients =
    {
        ("Dough", new Color(0.93f, 0.85f, 0.66f)), ("Sauce", new Color(0.78f, 0.13f, 0.17f)), ("Cheese", new Color(0.97f, 0.79f, 0.28f)),
        ("Pepperoni", new Color(0.63f, 0.11f, 0.11f)), ("Mushrooms", new Color(0.61f, 0.42f, 0.27f)),
    };
    private const string ScenePath = "Assets/Scenes/KitchenTest.unity";
    // Height of the kitchen floor in the truck body (FLOOR_Y of the reference)
    private const float FloorHeight = 0.62f;
    private static readonly Vector3 CookStart = new Vector3(0f, 0f, -0.4f);
    private static readonly Vector3 CameraPosition = new Vector3(0f, 6.4f, -6.6f);
    private static readonly Vector3 CameraTarget = new Vector3(0f, 0.6f, -0.9f);
    private const float CameraFieldOfView = 45f;

    /// <summary>Creates every missing story-003 asset and prefab. Returns false if one could not be made.</summary>
    [MenuItem("PizzaRush/Create Kitchen Prefabs")]
    public static bool CreateKitchenPrefabs()
    {
        // The HUD panel settings come from story 002's builder
        if (!RouteSceneBuilder.CreateRoutePrefabs()) return false;
        if (AssetDatabase.LoadAssetAtPath<KitchenTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<KitchenTuning>(), TuningPath);

        if (AssetDatabase.LoadAssetAtPath<KitchenPhysicsTuning>(PhysicsTuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<KitchenPhysicsTuning>(), PhysicsTuningPath);

        bool ok = CreateItemVisuals() && ConvertIngredients() && IngredientIconBuilder.CreateIcons() && CreateCook() && CookCharacterBuilder.Apply() && CreateKitchen() && AddPhysicsToKitchen() && AddOvenMachine() && MoveStationsToLayout() && PutIconsOnBins() && CreateTestTruck()
            && CreateUi("OrderBoard", typeof(OrderBoard)) && CreateUi("CookPrompt", typeof(CookPrompt)) && UpdateRack();
        AssetDatabase.SaveAssets();
        return ok;
    }

    /// <summary>Builds and saves the kitchen test scene from prefab instances, and adds it to the build.</summary>
    [MenuItem("PizzaRush/Build Kitchen Test Scene")]
    public static void BuildKitchenTestScene()
    {
        if (!CreateKitchenPrefabs()) return;
        BuildTestScene(ScenePath, null, true);
    }

    /// <summary>
    /// Builds and saves the cutting board's test scene (story 020): the kitchen test scene with the test kitchen tuning,
    /// which links TestCuttingLayout (Naples with the cutting board in place of the pepperoni bin) and a recipe of sliced
    /// mushrooms. Not in the build: play-mode tests load it by path.
    /// Command line: -executeMethod KitchenSceneBuilder.BuildMachineTestScene.
    /// </summary>
    [MenuItem("PizzaRush/Build Machine Test Scene")]
    public static void BuildMachineTestScene()
    {
        if (!CreateKitchenPrefabs() || !CreateCuttingBoardAssets() || !IngredientIconBuilder.CreateIcons()) return;
        BuildTestScene(MachineScenePath, TestTuningPath, false);
    }

    // A kitchen in a stationary test truck, its order board and prompt; tuningPath overrides the kitchen's tuning when set,
    // inBuild adds the scene to the build settings
    private static void BuildTestScene(string scenePath, string tuningPath, bool inBuild)
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Scenes");

        // Opening a new scene unloads assets no scene uses yet, so every asset is loaded after it
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(55f, -25f, 0f);

        GameObject cameraObject = new GameObject("KitchenCamera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = CameraFieldOfView;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.position = CameraPosition;
        cameraObject.transform.LookAt(CameraTarget);

        GameObject truck = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "KitchenTestTruck.prefab", scene);
        GameObject kitchen = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "Kitchen.prefab", scene);
        kitchen.transform.SetParent(truck.transform.Find("KitchenMount"), false);
        GameObject board = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "OrderBoard.prefab", scene);
        GameObject prompt = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "CookPrompt.prefab", scene);

        Kitchen kitchenComponent = kitchen.GetComponent<Kitchen>();
        OrderBoard boardComponent = board.GetComponent<OrderBoard>();
        CookPrompt promptComponent = prompt.GetComponent<CookPrompt>();
        if (tuningPath != null) DrivingTestSceneBuilder.SetReference(kitchenComponent, "_tuning", AssetDatabase.LoadAssetAtPath<KitchenTuning>(tuningPath));
        DrivingTestSceneBuilder.SetReference(boardComponent, "_kitchen", kitchenComponent);
        DrivingTestSceneBuilder.SetReference(promptComponent, "_kitchen", kitchenComponent);
        DrivingTestSceneBuilder.SetReference(promptComponent, "_camera", camera);

        if (kitchen.transform.parent == null || !Linked(boardComponent, "_kitchen") || !Linked(promptComponent, "_kitchen")
            || !Linked(promptComponent, "_camera") || !Linked(kitchenComponent, "_tuning"))
        {
            Debug.LogError("KitchenSceneBuilder: a scene link is missing (kitchen mount, board kitchen, prompt kitchen or camera, kitchen tuning); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, scenePath))
        {
            Debug.LogError("KitchenSceneBuilder: could not save " + scenePath);
            return;
        }
        if (inBuild && !EditorBuildSettings.scenes.Any(s => s.path == scenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(scenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("KitchenSceneBuilder: built " + scenePath);
    }

    // ---- The cutting board and its test layout (story 020) ----

    // Sliced mushrooms (made from mushrooms), the cutting board, the test layout (Naples with the board in place of the
    // pepperoni bin) and the test kitchen tuning that links it, each made only when missing. Naples is untouched.
    private static bool CreateCuttingBoardAssets()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Prefabs/Machines");
        Color slicedColor = new Color(0.8f, 0.66f, 0.48f);
        if (!Exists("KitchenIngredientSliced"))
        {
            // Three flat slices, tinted with the ingredient's colour like any loose ingredient
            GameObject loose = new GameObject("KitchenIngredientSliced");
            for (int i = 0; i < 3; i++)
                Part("Slice", PrimitiveType.Cylinder, loose.transform, Mat("KitchenItem", Color.white), new Vector3(0.045f * (i - 1), 0.02f + 0.014f * i, 0.03f * (i % 2)), new Vector3(0.13f, 0.01f, 0.1f));
            SavePlain(loose, "KitchenIngredientSliced");
        }
        string toppingPath = ToppingFolder + "ToppingSlicedMushrooms.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(toppingPath) == null)
        {
            // Flat slices where whole mushrooms sit round ones
            GameObject look = new GameObject("ToppingSlicedMushrooms");
            Vector2[] spots = { new Vector2(0.06f, 0.1f), new Vector2(-0.1f, 0.03f), new Vector2(0.02f, -0.11f), new Vector2(0.11f, -0.03f), new Vector2(-0.05f, -0.06f), new Vector2(-0.03f, 0.12f) };
            foreach (Vector2 spot in spots)
                Part("Slice", PrimitiveType.Cylinder, look.transform, Mat("SlicedMushroom", slicedColor), new Vector3(spot.x, 0.042f, spot.y), new Vector3(0.07f, 0.003f, 0.05f));
            PrefabUtility.SaveAsPrefabAsset(look, toppingPath);
            Object.DestroyImmediate(look);
        }
        IngredientDefinition sliced = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(SlicedPath);
        if (sliced == null)
        {
            sliced = ScriptableObject.CreateInstance<IngredientDefinition>();
            sliced.id = "sliced-mushrooms";
            sliced.displayName = "Sliced mushrooms";
            sliced.color = slicedColor;
            sliced.looseLook = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenIngredientSliced.prefab");
            sliced.pizzaLook = AssetDatabase.LoadAssetAtPath<GameObject>(toppingPath);
            sliced.madeFrom = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(IngredientFolder + "Mushrooms.asset");
            AssetDatabase.CreateAsset(sliced, SlicedPath);
        }
        if (AssetDatabase.LoadAssetAtPath<CuttingBoardTuning>(BoardTuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CuttingBoardTuning>(), BoardTuningPath);

        if (sliced.madeFrom == null)
        {
            Debug.LogError("KitchenSceneBuilder: " + SlicedPath + " names no Made From (mushrooms); the cutting board was not made.");
            return false;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CuttingBoardPath) == null)
        {
            // A small table with a board and a knife on it: a bin's footprint, about the counter's height
            Vector3 size = new Vector3(0.44f, 0.8f, 0.5f);
            KitchenStation station = Station("CuttingBoard", null, StationKind.Machine, Vector3.zero, size);
            Transform root = station.transform;
            Part("Table", PrimitiveType.Cube, root, Mat("KitchenWood", new Color(0.66f, 0.45f, 0.25f)), new Vector3(0f, (size.y - 0.04f) / 2f, 0f), new Vector3(size.x, size.y - 0.04f, size.z));
            Part("Board", PrimitiveType.Cube, root, Mat("CuttingBoardWood", new Color(0.88f, 0.74f, 0.52f)), new Vector3(0f, size.y - 0.02f, 0f), new Vector3(size.x - 0.06f, 0.04f, size.z - 0.1f));
            Part("Knife", PrimitiveType.Cube, root, Mat("KitchenSteel", new Color(0.6f, 0.64f, 0.68f)), new Vector3(size.x / 2f - 0.07f, size.y + 0.01f, 0f), new Vector3(0.03f, 0.012f, 0.24f));
            const float barWidth = 0.36f, barHeight = 1.15f;
            Part("ProgressBack", PrimitiveType.Cube, root, Mat("OvenBarBack", new Color(0.12f, 0.1f, 0.1f)), new Vector3(0f, barHeight, 0f), new Vector3(barWidth + 0.04f, 0.1f, 0.06f));
            Transform pivot = new GameObject("ProgressPivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(-barWidth / 2f, barHeight, -0.035f);
            Part("ProgressFill", PrimitiveType.Cube, pivot, Mat("BoardBarFill", new Color(0.3f, 0.9f, 0.35f)), new Vector3(barWidth / 2f, 0f, 0f), new Vector3(barWidth, 0.07f, 0.02f));
            CuttingBoard board = root.gameObject.AddComponent<CuttingBoard>();
            DrivingTestSceneBuilder.SetReference(board, "_tuning", AssetDatabase.LoadAssetAtPath<CuttingBoardTuning>(BoardTuningPath));
            DrivingTestSceneBuilder.SetReference(board, "_progressPivot", pivot);
            SerializedObject so = new SerializedObject(board);
            SerializedProperty products = so.FindProperty("_products");
            products.arraySize = 1;
            products.GetArrayElementAtIndex(0).objectReferenceValue = sliced;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!Save(root.gameObject, "Machines/CuttingBoard", board, "_tuning", "_progressPivot")) return false;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(TestLayoutPath) == null)
        {
            // The Naples layout, unpacked (its parts stay linked to their own prefabs), with the board where the pepperoni bin stood
            GameObject layout = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NaplesLayoutPath));
            PrefabUtility.UnpackPrefabInstance(layout, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            layout.name = "TestCuttingLayout";
            Transform bin = layout.transform.Find("BinPepperoni");
            if (bin == null)
            {
                Object.DestroyImmediate(layout);
                Debug.LogError("KitchenSceneBuilder: " + NaplesLayoutPath + " has no BinPepperoni to make room for the cutting board; " + TestLayoutPath + " not created.");
                return false;
            }
            GameObject boardObject = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CuttingBoardPath));
            boardObject.transform.SetParent(layout.transform, false);
            boardObject.transform.SetSiblingIndex(bin.GetSiblingIndex());
            boardObject.transform.localPosition = bin.localPosition;
            Object.DestroyImmediate(bin.gameObject);
            PrefabUtility.SaveAsPrefabAsset(layout, TestLayoutPath);
            Object.DestroyImmediate(layout);
            Debug.Log("KitchenSceneBuilder: created " + TestLayoutPath);
        }

        if (AssetDatabase.LoadAssetAtPath<KitchenTuning>(TestTuningPath) == null)
        {
            AssetDatabase.CopyAsset(TuningPath, TestTuningPath);
            KitchenTuning test = AssetDatabase.LoadAssetAtPath<KitchenTuning>(TestTuningPath);
            IngredientDefinition sauce = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(IngredientFolder + "Sauce.asset");
            IngredientDefinition cheese = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(IngredientFolder + "Cheese.asset");
            test.recipes = new List<Recipe>
            {
                new Recipe { name = "Margherita", toppings = new[] { sauce, cheese } },
                new Recipe { name = "Funghi Tagliati", toppings = new[] { sauce, cheese, sliced } },
            };
            test.layout = AssetDatabase.LoadAssetAtPath<KitchenLayout>(TestLayoutPath);
            EditorUtility.SetDirty(test);
        }
        AssetDatabase.SaveAssets();
        return true;
    }

    // ---- Item visuals (no scripts of ours) ----

    private static bool CreateItemVisuals()
    {
        if (!Exists("KitchenIngredient"))
        {
            GameObject ingredient = new GameObject("KitchenIngredient");
            Part("Body", PrimitiveType.Sphere, ingredient.transform, Mat("KitchenItem", Color.white), new Vector3(0f, 0.1f, 0f), new Vector3(0.2f, 0.2f, 0.2f));
            SavePlain(ingredient, "KitchenIngredient");
        }
        if (!Exists("KitchenPizza"))
        {
            // Children named after the ingredients are shown when the pizza has that topping
            GameObject pizza = new GameObject("KitchenPizza");
            Part("Base", PrimitiveType.Cylinder, pizza.transform, Mat("KitchenItem", Color.white), new Vector3(0f, 0.015f, 0f), new Vector3(0.46f, 0.015f, 0.46f));
            Part("Sauce", PrimitiveType.Cylinder, pizza.transform, Mat("Sauce", new Color(0.78f, 0.13f, 0.17f)), new Vector3(0f, 0.032f, 0f), new Vector3(0.4f, 0.003f, 0.4f));
            Part("Cheese", PrimitiveType.Cylinder, pizza.transform, Mat("Cheese", new Color(0.97f, 0.79f, 0.28f)), new Vector3(0f, 0.037f, 0f), new Vector3(0.34f, 0.003f, 0.34f));
            Transform pepperoni = new GameObject("Pepperoni").transform;
            pepperoni.SetParent(pizza.transform, false);
            Transform mushrooms = new GameObject("Mushrooms").transform;
            mushrooms.SetParent(pizza.transform, false);
            Vector2[] spots = { new Vector2(0.09f, 0.06f), new Vector2(-0.08f, 0.09f), new Vector2(-0.06f, -0.09f), new Vector2(0.08f, -0.08f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Part("Slice", PrimitiveType.Cylinder, pepperoni, Mat("Pepperoni", new Color(0.63f, 0.11f, 0.11f)), new Vector3(spots[i].x, 0.042f, spots[i].y), new Vector3(0.08f, 0.004f, 0.08f));
                Part("Mushroom", PrimitiveType.Sphere, mushrooms, Mat("Mushroom", new Color(0.61f, 0.42f, 0.27f)), new Vector3(-spots[i].y, 0.045f, spots[i].x), new Vector3(0.07f, 0.025f, 0.06f));
            }
            SavePlain(pizza, "KitchenPizza");
        }
        if (!Exists("KitchenBox"))
        {
            GameObject box = new GameObject("KitchenBox");
            Part("Box", PrimitiveType.Cube, box.transform, Mat("PizzaBox", new Color(0.82f, 0.66f, 0.43f)), new Vector3(0f, 0.04f, 0f), new Vector3(0.5f, 0.08f, 0.44f));
            Part("Label", PrimitiveType.Cube, box.transform, Mat("Sauce", new Color(0.78f, 0.13f, 0.17f)), new Vector3(0f, 0.081f, 0f), new Vector3(0.2f, 0.002f, 0.2f));
            SavePlain(box, "KitchenBox");
        }
        return true;
    }

    // ---- Ingredients as assets (story 020) ----

    /// <summary>
    /// Makes the ingredient assets and their topping prefabs when missing, and converts what was saved with the old
    /// Ingredient enum: each named topping child of KitchenPizza.prefab becomes its own prefab and leaves the pizza; recipes
    /// of every KitchenTuning asset and bins of Kitchen.prefab stored as numbers get the matching asset. Each converted
    /// recipe and bin is logged. Running it again changes nothing. Returns false when a saved list cannot be matched.
    /// </summary>
    [MenuItem("PizzaRush/Convert Ingredients To Assets")]
    public static bool ConvertIngredients()
    {
        DrivingTestSceneBuilder.EnsureFolder(IngredientFolder.TrimEnd('/'));
        DrivingTestSceneBuilder.EnsureFolder(ToppingFolder.TrimEnd('/'));

        // The pizza's topping children, found by name until now, become one prefab each, with their parts and materials
        string pizzaPath = PrefabFolder + "KitchenPizza.prefab";
        GameObject pizza = PrefabUtility.LoadPrefabContents(pizzaPath);
        bool split = false;
        foreach ((string name, Color _) in FirstIngredients)
        {
            Transform part = pizza.transform.Find(name);
            if (part == null) continue;
            string toppingPath = ToppingFolder + "Topping" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(toppingPath) == null)
            {
                GameObject look = new GameObject("Topping" + name);
                GameObject copy = Object.Instantiate(part.gameObject, look.transform, false);
                copy.name = name;
                copy.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(look, toppingPath);
                Object.DestroyImmediate(look);
                Debug.Log("KitchenSceneBuilder: created " + toppingPath);
            }
            Object.DestroyImmediate(part.gameObject);
            split = true;
        }
        if (split)
        {
            PrefabUtility.SaveAsPrefabAsset(pizza, pizzaPath);
            Debug.Log("KitchenSceneBuilder: updated " + pizzaPath + ": its topping children moved to " + ToppingFolder);
        }
        PrefabUtility.UnloadPrefabContents(pizza);

        GameObject loose = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenIngredient.prefab");
        IngredientDefinition[] byNumber = new IngredientDefinition[FirstIngredients.Length];
        for (int i = 0; i < FirstIngredients.Length; i++)
        {
            (string name, Color color) = FirstIngredients[i];
            string path = IngredientFolder + name + ".asset";
            byNumber[i] = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(path);
            if (byNumber[i] != null) continue;
            byNumber[i] = ScriptableObject.CreateInstance<IngredientDefinition>();
            byNumber[i].id = name.ToLowerInvariant();
            byNumber[i].displayName = name;
            byNumber[i].color = color;
            byNumber[i].looseLook = loose;
            byNumber[i].pizzaLook = AssetDatabase.LoadAssetAtPath<GameObject>(ToppingFolder + "Topping" + name + ".prefab");
            byNumber[i].isBase = name == "Dough";
            AssetDatabase.CreateAsset(byNumber[i], path);
            Debug.Log("KitchenSceneBuilder: created " + path);
        }
        IngredientDefinition sauce = byNumber[1], cheese = byNumber[2], pepperoni = byNumber[3], mushrooms = byNumber[4];

        // Recipes saved as numbers: Unity wrote each toppings list as little-endian 32-bit hex ("0100000002000000")
        foreach (string guid in AssetDatabase.FindAssets("t:KitchenTuning"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            KitchenTuning tuning = AssetDatabase.LoadAssetAtPath<KitchenTuning>(path);
            MatchCollection saved = Regex.Matches(File.ReadAllText(path), @"^[ \t]*toppings: ([0-9a-f]+)i?[ \t]*\r?$", RegexOptions.Multiline);
            if (saved.Count > 0 && saved.Count != tuning.recipes.Count)
            {
                Debug.LogError("KitchenSceneBuilder: " + path + " has " + tuning.recipes.Count + " recipes but " + saved.Count + " saved toppings lists; not converted.");
                return false;
            }
            for (int r = 0; r < saved.Count; r++)
            {
                string hex = saved[r].Groups[1].Value;
                tuning.recipes[r].toppings = Enumerable.Range(0, hex.Length / 8)
                    .Select(k => byNumber[System.Convert.ToInt32(hex.Substring(k * 8, 2), 16)]).ToArray();
                Debug.Log("KitchenSceneBuilder: " + path + " recipe " + tuning.recipes[r].name + " = " + string.Join(", ", tuning.recipes[r].toppings.Select(t => t.id)));
            }
            if (saved.Count > 0) EditorUtility.SetDirty(tuning);
            foreach (Recipe recipe in tuning.recipes)
                if (recipe.toppings == null || recipe.toppings.Length == 0 || recipe.toppings.Any(t => t == null))
                    Debug.LogWarning("KitchenSceneBuilder: " + path + " recipe " + recipe.name + " has no toppings (or a missing one) after the conversion; set them by hand.");
        }
        KitchenTuning naples = AssetDatabase.LoadAssetAtPath<KitchenTuning>(TuningPath);
        if (naples != null && naples.recipes.Count == 0)
        {
            // A fresh tuning: the four recipes of RECIPES in prototypes/pizza-rush-2/index.html
            naples.recipes = new List<Recipe>
            {
                new Recipe { name = "Margherita", toppings = new[] { sauce, cheese } },
                new Recipe { name = "Pepperoni", toppings = new[] { sauce, cheese, pepperoni } },
                new Recipe { name = "Funghi", toppings = new[] { sauce, cheese, mushrooms } },
                new Recipe { name = "Bianca", toppings = new[] { cheese, mushrooms } },
            };
            EditorUtility.SetDirty(naples);
        }

        // Bins of the Kitchen prefab saved as numbers ("_ingredient: 2"), matched to their component by file id
        string kitchenPath = PrefabFolder + "Kitchen.prefab";
        if (File.Exists(kitchenPath))
        {
            Dictionary<long, int> numbers = new Dictionary<long, int>();
            foreach (string block in File.ReadAllText(kitchenPath).Split("--- !u!"))
            {
                Match id = Regex.Match(block, @"^\d+ &(-?\d+)");
                Match number = Regex.Match(block, @"\n[ \t]*_ingredient: (\d+)\r?\n");
                if (id.Success && number.Success) numbers[long.Parse(id.Groups[1].Value)] = int.Parse(number.Groups[1].Value);
            }
            bool changed = false;
            foreach (KitchenStation bin in AssetDatabase.LoadAllAssetsAtPath(kitchenPath).OfType<KitchenStation>())
            {
                if (bin.Kind != StationKind.Bin || bin.Ingredient != null) continue;
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bin, out string _, out long fileId) || !numbers.TryGetValue(fileId, out int n))
                {
                    Debug.LogError("KitchenSceneBuilder: bin " + bin.name + " of " + kitchenPath + " has no ingredient and no saved number; set it by hand.");
                    return false;
                }
                DrivingTestSceneBuilder.SetReference(bin, "_ingredient", byNumber[n]);
                Debug.Log("KitchenSceneBuilder: " + kitchenPath + " " + bin.name + " = " + byNumber[n].id);
                changed = true;
            }
            if (changed) PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(kitchenPath));
        }
        AssetDatabase.SaveAssets();
        return true;
    }

    // ---- The cook ----

    private static bool CreateCook()
    {
        if (Exists("Cook")) return true;
        InputActionReference[] actions = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>().ToArray();
        InputActionReference Action(string name) => actions.FirstOrDefault(a => a.action != null && a.action.actionMap.name == "Cook" && a.action.name == name);

        // Root at the cook's feet; the model faces +z and is turned to the walking direction
        GameObject root = new GameObject("Cook");
        Transform model = new GameObject("Model").transform;
        model.SetParent(root.transform, false);
        Material white = Mat("CookWhite", new Color(0.97f, 0.96f, 0.94f));
        Part("Body", PrimitiveType.Capsule, model, white, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.45f, 0.5f));
        Part("Head", PrimitiveType.Sphere, model, Mat("CookSkin", new Color(0.95f, 0.76f, 0.61f)), new Vector3(0f, 1.08f, 0f), new Vector3(0.38f, 0.38f, 0.38f));
        Part("Hat", PrimitiveType.Cylinder, model, white, new Vector3(0f, 1.32f, 0f), new Vector3(0.32f, 0.1f, 0.32f));
        Part("Nose", PrimitiveType.Sphere, model, Mat("CookNose", new Color(0.88f, 0.31f, 0.29f)), new Vector3(0f, 1.06f, 0.19f), new Vector3(0.1f, 0.1f, 0.1f));
        Part("Kerchief", PrimitiveType.Cube, model, Mat("CookKerchief", new Color(0.82f, 0.25f, 0.18f)), new Vector3(0f, 0.84f, 0.2f), new Vector3(0.2f, 0.12f, 0.06f));

        CookController cook = root.AddComponent<CookController>();
        DrivingTestSceneBuilder.SetReference(cook, "_moveAction", Action("Move"));
        DrivingTestSceneBuilder.SetReference(cook, "_actAction", Action("Act"));
        DrivingTestSceneBuilder.SetReference(cook, "_model", model);
        return Save(root, "Cook", cook, "_moveAction", "_actAction", "_model");
    }

    // ---- The kitchen and its stations ----

    private static bool CreateKitchen()
    {
        if (Exists("Kitchen")) return true;
        GameObject root = new GameObject("Kitchen");
        Material wood = Mat("KitchenWood", new Color(0.66f, 0.45f, 0.25f));
        Material steel = Mat("KitchenSteel", new Color(0.6f, 0.64f, 0.68f));

        for (int i = 0; i < FirstIngredients.Length; i++)
        {
            Vector3 size = new Vector3(0.44f, 0.75f, 0.5f);
            string name = FirstIngredients[i].Name;
            KitchenStation bin = Station("Bin" + name, root.transform, StationKind.Bin, RefCentre(-1.12f, -1.35f + i * 0.56f, size), size);
            DrivingTestSceneBuilder.SetReference(bin, "_ingredient", AssetDatabase.LoadAssetAtPath<IngredientDefinition>(IngredientFolder + name + ".asset"));
            Part("Crate", PrimitiveType.Cube, bin.transform, wood, new Vector3(0f, size.y / 2f, 0f), size);
            // A plain cream lid; PutIconsOnBins lays the ingredient's icon on it (2026-12-20)
            Part("Contents", PrimitiveType.Cube, bin.transform, LidMaterial(), new Vector3(0f, size.y, 0f), new Vector3(size.x - 0.08f, 0.04f, size.z - 0.08f));
        }

        Vector3 ovenSize = new Vector3(0.57f, 0.95f, 0.72f);
        KitchenStation oven = Station("Oven", root.transform, StationKind.Machine, RefCentre(0.55f, -1.45f, ovenSize), ovenSize);
        Part("Body", PrimitiveType.Cube, oven.transform, Mat("OvenBody", new Color(0.23f, 0.25f, 0.27f)), new Vector3(0f, ovenSize.y / 2f, 0f), ovenSize);
        Transform glow = Part("Glow", PrimitiveType.Cube, oven.transform, Mat("OvenGlow", Color.white), new Vector3(0f, ovenSize.y + 0.01f, 0f), new Vector3(ovenSize.x - 0.1f, 0.02f, ovenSize.z - 0.1f));
        Part("Door", PrimitiveType.Cube, oven.transform, steel, new Vector3(-ovenSize.x / 2f - 0.02f, 0.5f, 0f), new Vector3(0.04f, 0.4f, 0.5f));
        const float barWidth = 0.5f, barHeight = 1.3f;
        Part("ProgressBack", PrimitiveType.Cube, oven.transform, Mat("OvenBarBack", new Color(0.12f, 0.1f, 0.1f)), new Vector3(0f, barHeight, 0f), new Vector3(barWidth + 0.04f, 0.1f, 0.06f));
        Transform pivot = new GameObject("ProgressPivot").transform;
        pivot.SetParent(oven.transform, false);
        pivot.localPosition = new Vector3(-barWidth / 2f, barHeight, -0.035f);
        // The pivot sits at the bar's left end and scales it: x scale 1 is a full bar
        Transform fill = Part("ProgressFill", PrimitiveType.Cube, pivot, Mat("OvenBarFill", Color.white), new Vector3(barWidth / 2f, 0f, 0f), new Vector3(barWidth, 0.07f, 0.02f));
        OvenMachine ovenMachine = oven.gameObject.AddComponent<OvenMachine>();
        DrivingTestSceneBuilder.SetReference(ovenMachine, "_progressPivot", pivot);
        DrivingTestSceneBuilder.SetReference(ovenMachine, "_progressFill", fill.GetComponent<Renderer>());
        DrivingTestSceneBuilder.SetReference(ovenMachine, "_glow", glow.GetComponent<Renderer>());

        Vector3 counterSize = new Vector3(0.62f, 0.85f, 1.95f);
        KitchenStation counter = Station("Counter", root.transform, StationKind.Counter, RefCentre(0.5f, -0.6f, counterSize), counterSize);
        Part("Body", PrimitiveType.Cube, counter.transform, wood, new Vector3(0f, (counterSize.y - 0.06f) / 2f, 0f), new Vector3(counterSize.x - 0.06f, counterSize.y - 0.06f, counterSize.z - 0.06f));
        Part("Top", PrimitiveType.Cube, counter.transform, Mat("CounterTop", new Color(0.81f, 0.85f, 0.88f)), new Vector3(0f, counterSize.y - 0.03f, 0f), new Vector3(counterSize.x, 0.06f, counterSize.z));

        Vector3 rackSize = new Vector3(0.57f, 1.55f, 1.0f);
        KitchenStation rack = Station("Rack", root.transform, StationKind.Rack, RefCentre(0.55f, 1.6f, rackSize), rackSize);
        foreach (Vector2 corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
            Part("Post", PrimitiveType.Cube, rack.transform, steel, new Vector3(corner.x * (rackSize.x / 2f - 0.03f), rackSize.y / 2f, corner.y * (rackSize.z / 2f - 0.03f)), new Vector3(0.04f, rackSize.y, 0.04f));
        foreach (float y in new[] { 0.1f, 0.58f, 1.06f, 1.52f })
            Part("Shelf", PrimitiveType.Cube, rack.transform, steel, new Vector3(0f, y, 0f), new Vector3(rackSize.x, 0.03f, rackSize.z));
        Transform[] slots = new Transform[6];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = new GameObject("Slot" + i).transform;
            slots[i].SetParent(rack.transform, false);
            // RACK_SLOTS: x 0.84, y by shelf, z 1.85 or 2.35 (reference), around the rack centre at 2.1
            slots[i].localPosition = new Vector3(0.84f - 0.835f, new[] { 0.12f, 0.6f, 1.08f }[i >> 1], (i & 1) == 0 ? 0.25f : -0.25f);
        }
        SerializedObject rackSo = new SerializedObject(rack);
        SerializedProperty slotList = rackSo.FindProperty("_slots");
        slotList.arraySize = slots.Length;
        for (int i = 0; i < slots.Length; i++) slotList.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
        rackSo.ApplyModifiedPropertiesWithoutUndo();

        Vector3 trashSize = new Vector3(0.46f, 0.7f, 0.55f);
        KitchenStation trash = Station("Trash", root.transform, StationKind.Trash, RefCentre(-1.12f, 2.45f, trashSize), trashSize);
        Part("Can", PrimitiveType.Cylinder, trash.transform, Mat("TrashCan", new Color(0.34f, 0.41f, 0.31f)), new Vector3(0f, trashSize.y / 2f, 0f), new Vector3(0.44f, trashSize.y / 2f, 0.44f));
        Part("Lid", PrimitiveType.Cylinder, trash.transform, Mat("TrashLid", new Color(0.25f, 0.3f, 0.24f)), new Vector3(0f, trashSize.y, 0f), new Vector3(0.48f, 0.025f, 0.48f));

        GameObject cook = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Cook.prefab"));
        cook.transform.SetParent(root.transform, false);
        cook.transform.localPosition = CookStart;

        Kitchen kitchen = root.AddComponent<Kitchen>();
        DrivingTestSceneBuilder.SetReference(kitchen, "_tuning", AssetDatabase.LoadAssetAtPath<KitchenTuning>(TuningPath));
        DrivingTestSceneBuilder.SetReference(kitchen, "_pizzaPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenPizza.prefab"));
        DrivingTestSceneBuilder.SetReference(kitchen, "_boxPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenBox.prefab"));
        if (!Linked(ovenMachine, "_progressPivot") || !Linked(ovenMachine, "_progressFill") || !Linked(ovenMachine, "_glow")
            || root.GetComponentsInChildren<KitchenStation>().Any(s => s.Kind == StationKind.Bin && !Linked(s, "_ingredient")))
        {
            Object.DestroyImmediate(root);
            Debug.LogError("KitchenSceneBuilder: the oven's progress bar or a bin's ingredient (" + IngredientFolder + ") could not be linked; Kitchen prefab not created.");
            return false;
        }
        return Save(root, "Kitchen", kitchen, "_tuning", "_pizzaPrefab", "_boxPrefab");
    }

    // Update step (story 020): the oven of a Kitchen prefab made before machines existed gets its OvenMachine, linked to
    // the bar and glow it already has, found by the names CreateKitchen gives them. The colours keep their defaults,
    // which are the values that prefab had saved. Nothing else of the prefab is touched.
    private static bool AddOvenMachine()
    {
        string path = PrefabFolder + "Kitchen.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        Transform oven = root.transform.Find("Oven");
        if (oven == null || oven.GetComponent<KitchenMachine>() != null)
        {
            PrefabUtility.UnloadPrefabContents(root);
            return true;
        }
        Transform[] parts = oven.GetComponentsInChildren<Transform>(true);
        Transform Named(string part) => parts.FirstOrDefault(p => p.name == part);
        OvenMachine machine = oven.gameObject.AddComponent<OvenMachine>();
        DrivingTestSceneBuilder.SetReference(machine, "_progressPivot", Named("ProgressPivot"));
        DrivingTestSceneBuilder.SetReference(machine, "_progressFill", Named("ProgressFill") != null ? Named("ProgressFill").GetComponent<Renderer>() : null);
        DrivingTestSceneBuilder.SetReference(machine, "_glow", Named("Glow") != null ? Named("Glow").GetComponent<Renderer>() : null);
        bool ok = Linked(machine, "_progressPivot") && Linked(machine, "_progressFill") && Linked(machine, "_glow");
        if (ok)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("KitchenSceneBuilder: updated " + path + ": the oven is an OvenMachine now (story 020)");
        }
        else Debug.LogError("KitchenSceneBuilder: the oven of " + path + " has no ProgressPivot, ProgressFill or Glow; OvenMachine not added.");
        PrefabUtility.UnloadPrefabContents(root);
        return ok;
    }

    // Update step (story 020): the stations standing on the Kitchen prefab move, unchanged (same positions, parts and links),
    // into NaplesLayout.prefab, and KitchenTuning.asset links that layout when it links none. CreateKitchen builds the
    // stations on the kitchen, so a fresh build goes through this step too.
    private static bool MoveStationsToLayout()
    {
        string kitchenPath = PrefabFolder + "Kitchen.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(kitchenPath);
        KitchenStation[] stations = root.GetComponentsInChildren<KitchenStation>(true).Where(s => s.transform.parent == root.transform).ToArray();
        if (stations.Length > 0)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NaplesLayoutPath) == null)
            {
                DrivingTestSceneBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(NaplesLayoutPath).Replace('\\', '/'));
                GameObject layout = new GameObject("NaplesLayout");
                layout.transform.SetParent(root.transform, false);
                layout.AddComponent<KitchenLayout>();
                foreach (KitchenStation station in stations) station.transform.SetParent(layout.transform, false);
                string missing = layout.GetComponent<KitchenLayout>().Missing();
                if (missing != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                    Debug.LogError("KitchenSceneBuilder: the Kitchen prefab's stations have no " + missing + "; NaplesLayout not created.");
                    return false;
                }
                PrefabUtility.SaveAsPrefabAsset(layout, NaplesLayoutPath);
                Object.DestroyImmediate(layout);
                Debug.Log("KitchenSceneBuilder: created " + NaplesLayoutPath + " from the stations of " + kitchenPath);
            }
            else foreach (KitchenStation station in stations) Object.DestroyImmediate(station.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, kitchenPath);
            Debug.Log("KitchenSceneBuilder: updated " + kitchenPath + ": its stations stand in the layout now (story 020)");
        }
        PrefabUtility.UnloadPrefabContents(root);

        KitchenTuning tuning = AssetDatabase.LoadAssetAtPath<KitchenTuning>(TuningPath);
        if (tuning.layout == null)
        {
            tuning.layout = AssetDatabase.LoadAssetAtPath<KitchenLayout>(NaplesLayoutPath);
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
        }
        return tuning.layout != null;
    }

    // Adds KitchenPhysics to the Kitchen prefab when it has none, and links its tuning when that is empty
    private static bool AddPhysicsToKitchen()
    {
        string path = PrefabFolder + "Kitchen.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            KitchenPhysics physics = root.GetComponent<KitchenPhysics>();
            if (physics == null) physics = root.AddComponent<KitchenPhysics>();
            if (!Linked(physics, "_tuning"))
                DrivingTestSceneBuilder.SetReference(physics, "_tuning", AssetDatabase.LoadAssetAtPath<KitchenPhysicsTuning>(PhysicsTuningPath));
            if (!Linked(physics, "_tuning"))
            {
                Debug.LogError("KitchenSceneBuilder: could not link " + PhysicsTuningPath + " to the Kitchen prefab's KitchenPhysics; Kitchen prefab not changed.");
                return false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // A stationary truck body with an open back, for playing the kitchen without driving (no scripts of ours)
    private static bool CreateTestTruck()
    {
        if (Exists("KitchenTestTruck")) return true;
        GameObject root = new GameObject("KitchenTestTruck");
        Material box = Mat("TruckBox", new Color(0.95f, 0.92f, 0.85f));
        Material floor = Mat("KitchenFloor", new Color(0.55f, 0.5f, 0.46f));
        // The kitchen floor spans x -1.12..1.12 and z -3.05..1.45
        Part("Body", PrimitiveType.Cube, root.transform, box, new Vector3(0f, FloorHeight / 2f - 0.01f, -0.8f), new Vector3(2.4f, FloorHeight - 0.02f, 4.7f));
        Part("Floor", PrimitiveType.Cube, root.transform, floor, new Vector3(0f, FloorHeight - 0.01f, -0.8f), new Vector3(2.24f, 0.02f, 4.5f));
        Part("WallLeft", PrimitiveType.Cube, root.transform, box, new Vector3(-1.16f, FloorHeight + 1.1f, -0.8f), new Vector3(0.08f, 2.2f, 4.7f));
        Part("WallRight", PrimitiveType.Cube, root.transform, box, new Vector3(1.16f, FloorHeight + 1.1f, -0.8f), new Vector3(0.08f, 2.2f, 4.7f));
        Part("WallFront", PrimitiveType.Cube, root.transform, box, new Vector3(0f, FloorHeight + 1.1f, 1.49f), new Vector3(2.4f, 2.2f, 0.08f));
        Part("Cab", PrimitiveType.Cube, root.transform, Mat("TruckCab", new Color(0.85f, 0.15f, 0.12f)), new Vector3(0f, 1.5f, 2.45f), new Vector3(2.4f, 2f, 1.8f));
        Part("Ground", PrimitiveType.Cube, root.transform, Mat("Asphalt", new Color(0.2f, 0.2f, 0.22f)), new Vector3(0f, -0.02f, 0f), new Vector3(30f, 0.02f, 30f));
        Transform mount = new GameObject("KitchenMount").transform;
        mount.SetParent(root.transform, false);
        mount.localPosition = new Vector3(0f, FloorHeight, 0f);
        SavePlain(root, "KitchenTestTruck");
        return true;
    }

    private static bool CreateUi(string name, System.Type script)
    {
        if (Exists(name)) return true;
        GameObject root = new GameObject(name);
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (document.panelSettings == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("KitchenSceneBuilder: " + PanelSettingsPath + " is missing; " + name + " prefab not created.");
            return false;
        }
        // The kitchen (and the camera) are scene links, set on the instance by the scene
        root.AddComponent(script);
        SavePlain(root, name);
        return true;
    }

    // ---- Helpers ----

    // Centre of a reference rect (x, z its near-left corner, truck-local, z backwards) with z flipped to +z forward
    private static Vector3 RefCentre(float x, float z, Vector3 size) => new Vector3(x + size.x / 2f, 0f, -(z + size.z / 2f));

    private static KitchenStation Station(string name, Transform parent, StationKind kind, Vector3 centre, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        KitchenStation station = go.AddComponent<KitchenStation>();
        SetEnum(station, "_kind", (int)kind);
        SerializedObject so = new SerializedObject(station);
        so.FindProperty("_size").vector3Value = size;
        so.ApplyModifiedPropertiesWithoutUndo();
        return station;
    }

    private static void SetEnum(Object target, string property, int value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(property).enumValueIndex = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform Part(string name, PrimitiveType type, Transform parent, Material material, Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        return part.transform;
    }

    private static Material Mat(string name, Color color) => DrivingTestSceneBuilder.GetMaterial(name, color);

    /// <summary>
    /// Puts each crate's ingredient icon on its lid (the user's request of 2026-12-20): the coloured top becomes a plain
    /// cream lid, and a flat picture lies on it, showing the icon of the order tickets. The picture is read from the
    /// crate's ingredient when the game starts (KitchenStation). Patches only crates without a lid picture, in the
    /// Naples and test layouts. Command line: -executeMethod KitchenSceneBuilder.PutIconsOnBins.
    /// </summary>
    [MenuItem("PizzaRush/Put Icons On The Crates")]
    public static bool PutIconsOnBins()
    {
        Material lid = LidMaterial(), picture = LidIconMaterial();
        if (lid == null || picture == null) return false;
        foreach (string path in new[] { NaplesLayoutPath, TestLayoutPath })
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (KitchenStation bin in root.GetComponentsInChildren<KitchenStation>())
                {
                    if (bin.Kind != StationKind.Bin || Linked(bin, "_lidIcon")) continue;
                    Transform contents = bin.transform.Find("Contents");
                    if (contents == null)
                    {
                        Debug.LogError("KitchenSceneBuilder: the crate '" + bin.name + "' in " + path + " has no Contents part; its lid was not dressed.");
                        return false;
                    }
                    contents.GetComponent<Renderer>().sharedMaterial = lid;
                    // Just above the lid, lying flat, its top towards the cab (the top of the cook's view)
                    Vector3 on = contents.localPosition + Vector3.up * (contents.localScale.y / 2f + 0.003f);
                    float side = Mathf.Min(contents.localScale.x, contents.localScale.z) - 0.04f;
                    Transform icon = Part("LidIcon", PrimitiveType.Quad, bin.transform, picture, on, new Vector3(side, side, 1f));
                    icon.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    icon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    DrivingTestSceneBuilder.SetReference(bin, "_lidIcon", icon.GetComponent<Renderer>());
                    changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return true;
    }

    /// <summary>
    /// The user's request of 2026-12-20: the boxed pizzas in the rack can be seen and counted. The tall rack becomes a
    /// low table with its boxes in two piles on top (<see cref="LowerTheRack"/>), and the kitchen's labels get the pizza
    /// icon of the rack's badge (<see cref="LinkRackIcon"/>). Command line: -executeMethod KitchenSceneBuilder.UpdateRack.
    /// </summary>
    [MenuItem("PizzaRush/Lower The Rack And Count Its Boxes")]
    public static bool UpdateRack() => LowerTheRack() && LinkRackIcon();

    // Turns each layout's tall shelf rack into a low table with its slots on top, two piles of three; a low rack is left alone
    private static bool LowerTheRack()
    {
        Material steel = Mat("KitchenSteel", new Color(0.6f, 0.64f, 0.68f));
        foreach (string path in new[] { NaplesLayoutPath, TestLayoutPath })
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                KitchenStation rack = root.GetComponentsInChildren<KitchenStation>().FirstOrDefault(s => s.Kind == StationKind.Rack);
                if (rack == null)
                {
                    Debug.LogError("KitchenSceneBuilder: " + path + " has no rack; it was not lowered.");
                    return false;
                }
                if (rack.Height <= LowRackHeight + 0.01f) continue;
                SerializedObject so = new SerializedObject(rack);
                Vector3 size = so.FindProperty("_size").vector3Value;
                size.y = LowRackHeight;
                so.FindProperty("_size").vector3Value = size;
                so.ApplyModifiedPropertiesWithoutUndo();

                foreach (Transform part in rack.transform.Cast<Transform>().Where(t => t.name == "Post" || t.name == "Shelf").ToList())
                    Object.DestroyImmediate(part.gameObject);
                foreach (Vector2 corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                    Part("Post", PrimitiveType.Cube, rack.transform, steel, new Vector3(corner.x * (size.x / 2f - 0.03f), (size.y - 0.03f) / 2f, corner.y * (size.z / 2f - 0.03f)), new Vector3(0.04f, size.y - 0.03f, 0.04f));
                Part("Shelf", PrimitiveType.Cube, rack.transform, steel, new Vector3(0f, 0.1f, 0f), new Vector3(size.x, 0.03f, size.z));
                Part("Top", PrimitiveType.Cube, rack.transform, steel, new Vector3(0f, size.y - 0.015f, 0f), new Vector3(size.x, 0.03f, size.z));

                // Slots come in pairs, one per pile, level by level: each level now sits one box higher on the top
                Transform[] slots = rack.Slots;
                for (int i = 0; i < slots.Length; i++)
                {
                    Vector3 p = slots[i].localPosition;
                    slots[i].localPosition = new Vector3(p.x, size.y + (i >> 1) * BoxStep, p.z);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return true;
    }

    // Gives the kitchen's labels the pizza icon of the rack's badge
    private static bool LinkRackIcon()
    {
        Sprite icon = IngredientIconBuilder.PizzaIcon();
        if (icon == null)
        {
            Debug.LogError("KitchenSceneBuilder: the pizza icon could not be made; the rack shows no count.");
            return false;
        }
        string path = PrefabFolder + "CookPrompt.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            CookPrompt prompt = root.GetComponent<CookPrompt>();
            if (Linked(prompt, "_rackIcon")) return true;
            DrivingTestSceneBuilder.SetReference(prompt, "_rackIcon", icon);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return true;
    }

    // The plain lid: the toon shader, so it shades and glows like the crate under it
    private static Material LidMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(LidMaterialPath);
        if (material != null) return material;
        Shader toon = Shader.Find("PizzaRush/StorybookToon");
        if (toon == null)
        {
            Debug.LogError("KitchenSceneBuilder: shader 'PizzaRush/StorybookToon' not found; the crate lids were not made.");
            return null;
        }
        material = new Material(toon);
        material.SetColor("_BaseColor", LidColor);
        AssetDatabase.CreateAsset(material, LidMaterialPath);
        return material;
    }

    // The lid picture: flat and cut out along the icon's edge. Draws nothing until a crate gives it its icon.
    private static Material LidIconMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(LidIconMaterialPath);
        if (material != null) return material;
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null)
        {
            Debug.LogError("KitchenSceneBuilder: shader 'Universal Render Pipeline/Unlit' not found; the crate lids were not made.");
            return null;
        }
        material = new Material(unlit);
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f));
        AssetDatabase.CreateAsset(material, LidIconMaterialPath);
        return material;
    }

    private static bool Exists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab") != null;

    private static bool Linked(Object target, string property)
    {
        SerializedProperty p = new SerializedObject(target).FindProperty(property);
        return p != null && p.objectReferenceValue != null;
    }

    private static bool Save(GameObject root, string name, Object component, params string[] required)
    {
        string[] missing = required.Where(p => !Linked(component, p)).ToArray();
        if (missing.Length > 0)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("KitchenSceneBuilder: could not link " + string.Join(", ", missing) + " for " + name
                + " (check " + TuningPath + " and the Cook map in " + ControlsPath + "); prefab not created.");
            return false;
        }
        SavePlain(root, name);
        return true;
    }

    private static void SavePlain(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("KitchenSceneBuilder: created " + PrefabFolder + name + ".prefab");
    }
}
