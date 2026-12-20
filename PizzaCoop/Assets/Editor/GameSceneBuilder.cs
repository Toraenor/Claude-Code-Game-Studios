using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the prefabs for story 004 (GameTruck = the Truck with the kitchen mounted on it and the cook's
/// camera, KitchenShell, CookCamera, SplitDriverHud, JoinScreen, GameRun, SplitScreenSetup),
/// GameTuning.asset and the Game scene (the city and the delivery run of story 008 + truck + kitchen + both cameras + driver HUD + order board
/// + cook prompt + join screen), without hand-editing Unity YAML.
/// Menus: PizzaRush/Create Game Prefabs, PizzaRush/Build Game Scene.
/// Command line: -executeMethod GameSceneBuilder.BuildGameScene.
/// Each prefab and asset is created only when missing, so edits made to it in the editor are kept.
/// The scene holds only prefab instances (plus a plain light); scene links are its only overrides.
/// </summary>
public static class GameSceneBuilder
{
    private const string TuningPath = "Assets/Data/GameTuning.asset";
    private const string CityTuningPath = "Assets/Data/CityTuning.asset";
    private const string RouteTuningPath = "Assets/Data/RouteTuning.asset";
    private const string TruckTuningPath = "Assets/Data/TruckTuning.asset";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string ScenePath = "Assets/Scenes/Game.unity";
    // The kitchen's floor sits on the truck chassis top (y 1.1); its 4.5 m (z -3.75..0.75 on the truck) end before the cab (z 0.9)
    private static readonly Vector3 KitchenMountPosition = new Vector3(0f, 1.1f, -0.7f);
    // The placeholder truck's Box is 4.2 m long; it is stretched to 4.8 m (z -3.9..0.9) so the kitchen and its low walls fit inside
    private const float TruckBoxLength = 4.8f;
    private const float TruckBoxCenterZ = -1.5f;
    // The order board in the cook's half: smaller than the full-screen one so it leaves the kitchen clear
    private const float SplitBoardWidth = 210f;
    private const int SplitBoardTitleSize = 18;
    private const int SplitBoardNameSize = 16;
    private const int SplitBoardDetailSize = 12;
    private const float SplitBoardMargin = 12f;
    private const float SplitBoardPadding = 8f;
    private const float ShellWallHeight = 0.5f;
    private const float ShellWallThickness = 0.08f;
    // The driver HUD's progress bar must fit half the screen (the stock bar is as wide as the whole half)
    private const float SplitHudBarWidth = 520f;
    private const int JoinSortingOrder = 10;
    private const int EndSortingOrder = 11;

    /// <summary>Creates every missing story-004 asset and prefab. Returns false if one could not be made.</summary>
    [MenuItem("PizzaRush/Create Game Prefabs")]
    public static bool CreateGamePrefabs()
    {
        if (!KitchenSceneBuilder.CreateKitchenPrefabs()) return false;
        AssetDatabase.ImportAsset(ControlsPath);
        if (AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameTuning>(), TuningPath);
        GameTuning tuning = AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath);

        NameLayers(tuning);
        bool ok = CreateCookCamera(tuning) && CreateShell(tuning) && CreateGameTruck(tuning) && CreateSplitHud() && CreateSplitBoard()
            && CreateSwayGauge() && CreateEndScreen() && CreateJoinScreen() && CreateGameRun() && CreateSplitScreenSetup() && CreateShiftLoader();
        AssetDatabase.SaveAssets();
        return ok;
    }

    /// <summary>Builds and saves the Game scene (the city with the delivery run) from prefab instances, and adds it to the build.</summary>
    [MenuItem("PizzaRush/Build Game Scene")]
    public static void BuildGameScene()
    {
        if (!CreateGamePrefabs() || !CitySceneBuilder.CreateCityPrefabs() || !DeliveryBuilder.CreateDeliveryPrefabs()) return;
        DrivingTestSceneBuilder.EnsureFolder("Assets/Scenes");

        // Opening a new scene unloads assets no scene uses yet, so every asset is loaded after it
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Storybook look: sun, sky, ambient, fog and grade all come from the Atmosphere prefab (art bible, Section 2)
        DrivingTestSceneBuilder.Instantiate("Assets/Prefabs/Atmosphere.prefab", scene);

        GameObject city = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "City.prefab", scene);
        GameObject delivery = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "DeliveryRun.prefab", scene);
        GameObject truck = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "GameTruck.prefab", scene);
        GameObject driverCamera = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "DriverCamera.prefab", scene);
        GameObject hud = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "DeliveryHud.prefab", scene);
        GameObject board = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "SplitOrderBoard.prefab", scene);
        GameObject prompt = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "CookPrompt.prefab", scene);
        GameObject join = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "JoinScreen.prefab", scene);
        GameObject gauge = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "KitchenSwayGauge.prefab", scene);
        GameObject endScreen = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "EndScreen.prefab", scene);
        GameObject gameRun = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "GameRun.prefab", scene);
        GameObject split = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "SplitScreenSetup.prefab", scene);
        // Alpha: sound, the run's audio cues and the pause menu (prefabs made by AlphaBuilder)
        AlphaBuilder.EnsurePrefabs();
        DrivingTestSceneBuilder.Instantiate(PrefabFolder + "AudioDirector.prefab", scene);
        GameObject runAudio = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "RunAudio.prefab", scene);
        GameObject pause = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "PauseMenu.prefab", scene);
        GameObject loader = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "ShiftLoader.prefab", scene);
        CityTuning cityTuning = AssetDatabase.LoadAssetAtPath<CityTuning>(CityTuningPath);
        RouteTuning routeTuning = AssetDatabase.LoadAssetAtPath<RouteTuning>(RouteTuningPath);
        TruckTuning truckTuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TruckTuningPath);

        CityBuilder builder = city.GetComponent<CityBuilder>();
        DeliveryRun run = delivery.GetComponent<DeliveryRun>();
        TruckController controller = truck.GetComponent<TruckController>();
        ChaseCamera chase = driverCamera.GetComponent<ChaseCamera>();
        Kitchen kitchen = truck.GetComponentInChildren<Kitchen>();
        KitchenPhysics kitchenPhysics = kitchen != null ? kitchen.GetComponent<KitchenPhysics>() : null;
        KitchenSwayGauge swayGauge = gauge.GetComponent<KitchenSwayGauge>();
        CookController cook = truck.GetComponentInChildren<CookController>();
        Camera cookCamera = truck.GetComponentInChildren<Camera>();
        DeliveryHud deliveryHud = hud.GetComponent<DeliveryHud>();
        OrderBoard orderBoard = board.GetComponent<OrderBoard>();
        CookPrompt cookPrompt = prompt.GetComponent<CookPrompt>();
        GameRun gameRunComponent = gameRun.GetComponent<GameRun>();
        SplitScreenSetup splitSetup = split.GetComponent<SplitScreenSetup>();
        ShiftLoader shiftLoader = loader.GetComponent<ShiftLoader>();

        DrivingTestSceneBuilder.SetReference(builder, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(controller, "_roadSource", builder);
        DrivingTestSceneBuilder.SetReference(chase, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(run, "_city", builder);
        DrivingTestSceneBuilder.SetReference(run, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(deliveryHud, "_run", run);
        DrivingTestSceneBuilder.SetReference(deliveryHud, "_camera", driverCamera.GetComponent<Camera>());
        DrivingTestSceneBuilder.SetReference(orderBoard, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(orderBoard, "_deliveries", run);
        DrivingTestSceneBuilder.SetReference(cookPrompt, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(cookPrompt, "_camera", cookCamera);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_join", join.GetComponent<JoinScreen>());
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_cook", cook);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_run", run);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_endScreen", endScreen.GetComponent<EndScreen>());
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_shift", shiftLoader);
        DrivingTestSceneBuilder.SetReference(shiftLoader, "_city", builder);
        DrivingTestSceneBuilder.SetReference(shiftLoader, "_delivery", run);
        DrivingTestSceneBuilder.SetReference(shiftLoader, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(runAudio.GetComponent<RunAudio>(), "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(runAudio.GetComponent<RunAudio>(), "_delivery", run);
        DrivingTestSceneBuilder.SetReference(pause.GetComponent<PauseMenu>(), "_run", gameRunComponent);
        DrivingTestSceneBuilder.SetReference(swayGauge, "_physics", kitchenPhysics);
        DrivingTestSceneBuilder.SetReference(splitSetup, "_cookCamera", cookCamera);
        DrivingTestSceneBuilder.SetReference(splitSetup, "_driverCamera", driverCamera.GetComponent<Camera>());
        SetList(splitSetup, "_cookDocuments", board.GetComponent<UIDocument>(), prompt.GetComponent<UIDocument>());
        SetList(splitSetup, "_driverDocuments", hud.GetComponent<UIDocument>(), gauge.GetComponent<UIDocument>());

        // Start in the right-hand lane of a street, facing +Z
        Vector2 start = new CityLayout(cityTuning, routeTuning, 1, 1).Start;
        truck.transform.SetPositionAndRotation(new Vector3(start.x, 0f, start.y), Quaternion.identity);
        driverCamera.transform.position = truck.transform.position + Vector3.back * truckTuning.cameraBack + Vector3.up * truckTuning.cameraUp;

        if (!Linked(builder, "_truck") || !Linked(controller, "_roadSource") || !Linked(chase, "_truck") || !Linked(chase, "_tuning")
            || !Linked(run, "_city") || !Linked(run, "_kitchen") || !Linked(run, "_tuning") || !Linked(run, "_beaconPrefab")
            || !Linked(deliveryHud, "_run") || !Linked(deliveryHud, "_camera") || kitchen == null || cook == null || cookCamera == null
            || !Linked(orderBoard, "_kitchen") || !Linked(orderBoard, "_deliveries") || !Linked(cookPrompt, "_kitchen") || !Linked(cookPrompt, "_camera")
            || !Linked(gameRunComponent, "_join") || !Linked(gameRunComponent, "_truck") || !Linked(gameRunComponent, "_cook") || !Linked(gameRunComponent, "_run")
            || !Linked(gameRunComponent, "_kitchen") || !Linked(gameRunComponent, "_endScreen") || !Linked(swayGauge, "_physics")
            || !Linked(pause.GetComponent<PauseMenu>(), "_run") || !Linked(runAudio.GetComponent<RunAudio>(), "_kitchen")
            || !Linked(splitSetup, "_cookCamera") || !Linked(splitSetup, "_driverCamera") || !Linked(splitSetup, "_tuning")
            || !ListLinked(splitSetup, "_cookDocuments") || !ListLinked(splitSetup, "_driverDocuments")
            || !Linked(gameRunComponent, "_shift") || !Linked(shiftLoader, "_tour") || !Linked(shiftLoader, "_city") || !Linked(shiftLoader, "_delivery") || !Linked(shiftLoader, "_kitchen"))
        {
            Debug.LogError("GameSceneBuilder: a scene link is missing (city truck, truck road, camera truck, delivery run, HUD run or camera, board or prompt kitchen, cook camera, game run, sway gauge or split-screen links); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("GameSceneBuilder: could not save " + ScenePath);
            return;
        }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("GameSceneBuilder: built " + ScenePath);
    }

    // ---- Prefabs ----

    // A plain Unity camera: no script of ours, no audio listener (the driver's camera has the only one)
    private static bool CreateCookCamera(GameTuning tuning)
    {
        if (Exists("CookCamera")) return true;
        GameObject root = new GameObject("CookCamera");
        Camera camera = root.AddComponent<Camera>();
        camera.fieldOfView = tuning.cookCameraFieldOfView;
        root.transform.SetLocalPositionAndRotation(tuning.cookCameraPosition, Quaternion.Euler(tuning.cookCameraPitch, 0f, 0f));
        return SavePlain(root, "CookCamera");
    }

    // The kitchen's floor and low walls, seen by the cook's camera only (no scripts of ours)
    private static bool CreateShell(GameTuning tuning)
    {
        if (Exists("KitchenShell")) return true;
        GameObject root = new GameObject("KitchenShell");
        Material floor = DrivingTestSceneBuilder.GetMaterial("KitchenFloor", new Color(0.55f, 0.5f, 0.46f));
        Material wall = DrivingTestSceneBuilder.GetMaterial("TruckBox", new Color(0.95f, 0.92f, 0.85f));
        // The kitchen's floor rect: x -1.12..1.12, z -3.05..1.45 (Kitchen._floor)
        const float x0 = -1.12f, x1 = 1.12f, z0 = -3.05f, z1 = 1.45f;
        Part("Floor", root.transform, floor, new Vector3(0f, 0.01f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.02f, z1 - z0));
        float wallY = 0.02f + ShellWallHeight / 2f;
        Part("WallLeft", root.transform, wall, new Vector3(x0 - ShellWallThickness / 2f, wallY, (z0 + z1) / 2f), new Vector3(ShellWallThickness, ShellWallHeight, z1 - z0));
        Part("WallRight", root.transform, wall, new Vector3(x1 + ShellWallThickness / 2f, wallY, (z0 + z1) / 2f), new Vector3(ShellWallThickness, ShellWallHeight, z1 - z0));
        Part("WallBack", root.transform, wall, new Vector3(0f, wallY, z0 - ShellWallThickness / 2f), new Vector3(x1 - x0 + 2f * ShellWallThickness, ShellWallHeight, ShellWallThickness));
        Part("WallFront", root.transform, wall, new Vector3(0f, wallY, z1 + ShellWallThickness / 2f), new Vector3(x1 - x0 + 2f * ShellWallThickness, ShellWallHeight, ShellWallThickness));
        SetLayerRecursive(root, tuning.cookOnlyLayer);
        return SavePlain(root, "KitchenShell");
    }

    // A variant of the Truck: the kitchen rides on a mount on its chassis, the Box (roof and upper walls) is the cut-away
    private static bool CreateGameTruck(GameTuning tuning)
    {
        if (Exists("GameTruck")) return true;
        GameObject root = Instantiate("Truck");
        Transform box = root.transform.Find("Box");
        if (box == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("GameSceneBuilder: the Truck prefab has no 'Box' part; GameTruck not created.");
            return false;
        }
        SetLayerRecursive(box.gameObject, tuning.cutAwayLayer);
        Vector3 scale = box.localScale;
        scale.z = TruckBoxLength;
        box.localScale = scale;
        Vector3 boxPosition = box.localPosition;
        boxPosition.z = TruckBoxCenterZ;
        box.localPosition = boxPosition;

        Transform mount = new GameObject("KitchenMount").transform;
        mount.SetParent(root.transform, false);
        mount.localPosition = KitchenMountPosition;
        Instantiate("Kitchen").transform.SetParent(mount, false);
        Instantiate("KitchenShell").transform.SetParent(mount, false);
        Instantiate("CookCamera").transform.SetParent(mount, false);
        return SavePlain(root, "GameTruck");
    }

    private static bool CreateSplitHud()
    {
        if (Exists("SplitDriverHud")) return true;
        GameObject root = Instantiate("DriverHud");
        SerializedObject so = new SerializedObject(root.GetComponent<DriverHud>());
        so.FindProperty("_barWidth").floatValue = SplitHudBarWidth;
        so.ApplyModifiedPropertiesWithoutUndo();
        return SavePlain(root, "SplitDriverHud");
    }

    private static bool CreateSplitBoard()
    {
        if (Exists("SplitOrderBoard")) return true;
        GameObject root = Instantiate("OrderBoard");
        SerializedObject so = new SerializedObject(root.GetComponent<OrderBoard>());
        so.FindProperty("_width").floatValue = SplitBoardWidth;
        so.FindProperty("_titleSize").intValue = SplitBoardTitleSize;
        so.FindProperty("_nameSize").intValue = SplitBoardNameSize;
        so.FindProperty("_detailSize").intValue = SplitBoardDetailSize;
        so.FindProperty("_margin").floatValue = SplitBoardMargin;
        so.FindProperty("_padding").floatValue = SplitBoardPadding;
        so.ApplyModifiedPropertiesWithoutUndo();
        return SavePlain(root, "SplitOrderBoard");
    }

    // Names the two cut-away layers in Project Settings > Tags and Layers, when they have no name yet
    private static void NameLayers(GameTuning tuning)
    {
        SerializedObject tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        foreach ((int index, string name) in new[] { (tuning.cutAwayLayer, tuning.cutAwayLayerName), (tuning.cookOnlyLayer, tuning.cookOnlyLayerName) })
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(layer.stringValue)) layer.stringValue = name;
            else if (layer.stringValue != name) Debug.LogWarning("GameSceneBuilder: layer " + index + " is already named '" + layer.stringValue + "'; GameTuning expects '" + name + "'.");
        }
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool CreateSwayGauge()
    {
        if (Exists("KitchenSwayGauge")) return true;
        GameObject root = new GameObject("KitchenSwayGauge");
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        KitchenSwayGauge gauge = root.AddComponent<KitchenSwayGauge>();
        // The kitchen physics is a scene link, set on the instance by the scene
        return Save(root, "KitchenSwayGauge", gauge, document.panelSettings);
    }

    private static bool CreateEndScreen()
    {
        if (Exists("EndScreen")) return true;
        GameObject root = new GameObject("EndScreen");
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        document.sortingOrder = EndSortingOrder;
        EndScreen screen = root.AddComponent<EndScreen>();
        DrivingTestSceneBuilder.SetReference(screen, "_restartAction", Action("Lobby", "Start"));
        return Save(root, "EndScreen", screen, document.panelSettings, "_restartAction");
    }

    private static bool CreateJoinScreen()
    {
        if (Exists("JoinScreen")) return true;
        GameObject root = new GameObject("JoinScreen");
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        document.sortingOrder = JoinSortingOrder;
        JoinScreen join = root.AddComponent<JoinScreen>();
        DrivingTestSceneBuilder.SetReference(join, "_joinAction", Action("Lobby", "Join"));
        DrivingTestSceneBuilder.SetReference(join, "_startAction", Action("Lobby", "Start"));
        DrivingTestSceneBuilder.SetReference(join, "_swapAction", Action("Lobby", "Swap"));
        DrivingTestSceneBuilder.SetReference(join, "_leaveAction", Action("Lobby", "Leave"));
        return Save(root, "JoinScreen", join, document.panelSettings, "_joinAction", "_startAction", "_swapAction", "_leaveAction");
    }

    private static bool CreateGameRun()
    {
        if (Exists("GameRun")) return true;
        GameObject root = new GameObject("GameRun");
        GameRun run = root.AddComponent<GameRun>();
        DrivingTestSceneBuilder.SetReference(run, "_tuning", AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath));
        DrivingTestSceneBuilder.SetReference(run, "_driverMapAction", Action("Driver", "Steer"));
        DrivingTestSceneBuilder.SetReference(run, "_cookMapAction", Action("Cook", "Move"));
        // _join, _truck, _cook and _run are scene links, set on the instance by the scene
        return Save(root, "GameRun", run, null, "_tuning", "_driverMapAction", "_cookMapAction");
    }

    // Story 019: builds the scene from the picked shift; the city, run and kitchen are scene links
    private static bool CreateShiftLoader()
    {
        if (Exists("ShiftLoader")) return true;
        TourDefinition tour = TourBuilder.EnsureTour();
        GameObject root = new GameObject("ShiftLoader");
        ShiftLoader loader = root.AddComponent<ShiftLoader>();
        DrivingTestSceneBuilder.SetReference(loader, "_tour", tour);
        return Save(root, "ShiftLoader", loader, null, "_tour");
    }

    private static bool CreateSplitScreenSetup()
    {
        if (Exists("SplitScreenSetup")) return true;
        GameObject root = new GameObject("SplitScreenSetup");
        SplitScreenSetup setup = root.AddComponent<SplitScreenSetup>();
        DrivingTestSceneBuilder.SetReference(setup, "_tuning", AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath));
        // The cameras and documents are scene links, set on the instance by the scene
        return Save(root, "SplitScreenSetup", setup, null, "_tuning");
    }

    // ---- Helpers ----

    private static InputActionReference Action(string map, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>()
            .FirstOrDefault(a => a.action != null && a.action.actionMap.name == map && a.action.name == name);

    private static GameObject Instantiate(string prefabName) =>
        (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefabName + ".prefab"));

    private static void SetLayerRecursive(GameObject root, int layer)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    private static void Part(string name, Transform parent, Material material, Vector3 position, Vector3 scale) =>
        DrivingTestSceneBuilder.CreatePart(name, parent, material, position, scale, false);

    private static void SetList(Object target, string property, params Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(property);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool ListLinked(Object target, string property)
    {
        SerializedProperty list = new SerializedObject(target).FindProperty(property);
        if (list == null || list.arraySize == 0) return false;
        for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == null) return false;
        return true;
    }

    private static bool Exists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab") != null;

    private static bool Linked(Object target, string property)
    {
        if (target == null) return false;
        SerializedProperty p = new SerializedObject(target).FindProperty(property);
        return p != null && p.objectReferenceValue != null;
    }

    private static bool Save(GameObject root, string name, Object component, PanelSettings panel, params string[] required)
    {
        string[] missing = required.Where(p => !Linked(component, p)).ToArray();
        bool panelMissing = (component is JoinScreen || component is EndScreen || component is KitchenSwayGauge) && panel == null;
        if (missing.Length > 0 || panelMissing)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("GameSceneBuilder: could not link " + string.Join(", ", missing) + (panelMissing ? " (panel settings)" : "") + " for " + name
                + " (check " + TuningPath + ", " + PanelSettingsPath + " and the Lobby map in " + ControlsPath + "); prefab not created.");
            return false;
        }
        return SavePlain(root, name);
    }

    private static bool SavePlain(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("GameSceneBuilder: created " + PrefabFolder + name + ".prefab");
        return true;
    }
}
