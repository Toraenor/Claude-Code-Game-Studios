using System.Linq;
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
/// </summary>
public static class KitchenSceneBuilder
{
    private const string TuningPath = "Assets/Data/KitchenTuning.asset";
    private const string PhysicsTuningPath = "Assets/Data/KitchenPhysicsTuning.asset";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string PrefabFolder = "Assets/Prefabs/";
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

        bool ok = CreateItemVisuals() && CreateCook() && CookCharacterBuilder.Apply() && CreateKitchen() && AddPhysicsToKitchen() && CreateTestTruck()
            && CreateUi("OrderBoard", typeof(OrderBoard)) && CreateUi("CookPrompt", typeof(CookPrompt));
        AssetDatabase.SaveAssets();
        return ok;
    }

    /// <summary>Builds and saves the kitchen test scene from prefab instances, and adds it to the build.</summary>
    [MenuItem("PizzaRush/Build Kitchen Test Scene")]
    public static void BuildKitchenTestScene()
    {
        if (!CreateKitchenPrefabs()) return;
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
        DrivingTestSceneBuilder.SetReference(boardComponent, "_kitchen", kitchenComponent);
        DrivingTestSceneBuilder.SetReference(promptComponent, "_kitchen", kitchenComponent);
        DrivingTestSceneBuilder.SetReference(promptComponent, "_camera", camera);

        if (kitchen.transform.parent == null || !Linked(boardComponent, "_kitchen") || !Linked(promptComponent, "_kitchen")
            || !Linked(promptComponent, "_camera") || !Linked(kitchenComponent, "_tuning"))
        {
            Debug.LogError("KitchenSceneBuilder: a scene link is missing (kitchen mount, board kitchen, prompt kitchen or camera, kitchen tuning); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("KitchenSceneBuilder: could not save " + ScenePath);
            return;
        }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("KitchenSceneBuilder: built " + ScenePath);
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

        Ingredient[] kinds = { Ingredient.Dough, Ingredient.Sauce, Ingredient.Cheese, Ingredient.Pepperoni, Ingredient.Mushrooms };
        Color[] colors = { new Color(0.93f, 0.85f, 0.66f), new Color(0.78f, 0.13f, 0.17f), new Color(0.97f, 0.79f, 0.28f), new Color(0.63f, 0.11f, 0.11f), new Color(0.61f, 0.42f, 0.27f) };
        for (int i = 0; i < kinds.Length; i++)
        {
            Vector3 size = new Vector3(0.44f, 0.75f, 0.5f);
            KitchenStation bin = Station("Bin" + kinds[i], root.transform, StationKind.Bin, RefCentre(-1.12f, -1.35f + i * 0.56f, size), size);
            SetEnum(bin, "_ingredient", (int)kinds[i]);
            Part("Crate", PrimitiveType.Cube, bin.transform, wood, new Vector3(0f, size.y / 2f, 0f), size);
            Part("Contents", PrimitiveType.Cube, bin.transform, Mat("Bin" + kinds[i], colors[i]), new Vector3(0f, size.y, 0f), new Vector3(size.x - 0.08f, 0.04f, size.z - 0.08f));
        }

        Vector3 ovenSize = new Vector3(0.57f, 0.95f, 0.72f);
        KitchenStation oven = Station("Oven", root.transform, StationKind.Oven, RefCentre(0.55f, -1.45f, ovenSize), ovenSize);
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
        DrivingTestSceneBuilder.SetReference(oven, "_progressPivot", pivot);
        DrivingTestSceneBuilder.SetReference(oven, "_progressFill", fill.GetComponent<Renderer>());
        DrivingTestSceneBuilder.SetReference(oven, "_glow", glow.GetComponent<Renderer>());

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
        DrivingTestSceneBuilder.SetReference(kitchen, "_ingredientPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenIngredient.prefab"));
        DrivingTestSceneBuilder.SetReference(kitchen, "_pizzaPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenPizza.prefab"));
        DrivingTestSceneBuilder.SetReference(kitchen, "_boxPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "KitchenBox.prefab"));
        if (!Linked(oven, "_progressPivot") || !Linked(oven, "_progressFill") || !Linked(oven, "_glow"))
        {
            Object.DestroyImmediate(root);
            Debug.LogError("KitchenSceneBuilder: the oven's progress bar could not be linked; Kitchen prefab not created.");
            return false;
        }
        return Save(root, "Kitchen", kitchen, "_tuning", "_ingredientPrefab", "_pizzaPrefab", "_boxPrefab");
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
