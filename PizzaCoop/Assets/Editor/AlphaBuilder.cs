using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the alpha's flow pieces: the AudioDirector, RunAudio, PauseMenu, MainMenu, CitySelect (story 019), SlotPicker (story 037) and MenuBackdrop prefabs, the save-slot settings, the
/// MainMenu scene, and the small migrations of existing prefabs (EndScreen and JoinScreen get their Menu-map actions,
/// GameTruck gets its engine sound). Menu: PizzaRush/Build Alpha; batch: -executeMethod AlphaBuilder.BuildAll.
/// Prefabs are created only when missing (the user's edits stay); the migrations only add what is absent.
/// </summary>
public static class AlphaBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";
    private const string HudPanelPath = "Assets/Data/HudPanelSettings.asset";
    private const string MenuPanelPath = "Assets/Data/MenuPanelSettings.asset";
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SaveSlotsPath = "Assets/Data/SaveSlots.asset";

    /// <summary>Builds everything the alpha needs and the two scenes.</summary>
    [MenuItem("PizzaRush/Build Alpha")]
    public static void BuildAll()
    {
        EnsurePrefabs();
        BuildMenuScene();
        GameSceneBuilder.BuildGameScene();
        // The menu scene is the first scene of the build
        System.Collections.Generic.List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != MenuScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("AlphaBuilder: done");
    }

    private static InputActionReference Action(string map, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>()
            .FirstOrDefault(a => a.action != null && a.action.actionMap.name == map && a.action.name == name);

    private static bool Exists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab") != null;

    /// <summary>Creates the missing prefabs and migrates the existing ones.</summary>
    public static void EnsurePrefabs()
    {
        EnsurePanelSettings();
        PanelSettings menuPanel = AssetDatabase.LoadAssetAtPath<PanelSettings>(MenuPanelPath);
        if (!Exists("AudioDirector"))
        {
            GameObject go = new GameObject("AudioDirector");
            go.AddComponent<AudioDirector>();
            Save(go, "AudioDirector");
        }
        if (!Exists("RunAudio"))
        {
            GameObject go = new GameObject("RunAudio");
            go.AddComponent<RunAudio>();
            Save(go, "RunAudio");
        }
        if (!Exists("PauseMenu"))
        {
            GameObject go = new GameObject("PauseMenu");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = menuPanel; doc.sortingOrder = 12;
            go.AddComponent<MenuInput>();
            PauseMenu pause = go.AddComponent<PauseMenu>();
            WireMenuInput(go.GetComponent<MenuInput>());
            DrivingTestSceneBuilder.SetReference(pause, "_pauseAction", Action("Menu", "Pause"));
            Save(go, "PauseMenu");
        }
        if (!Exists("MainMenu"))
        {
            GameObject go = new GameObject("MainMenu");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = menuPanel; doc.sortingOrder = 5;
            go.AddComponent<MenuInput>();
            go.AddComponent<MainMenuScreen>();
            WireMenuInput(go.GetComponent<MenuInput>());
            Save(go, "MainMenu");
        }
        if (!Exists("CitySelect"))
        {
            // Story 019: the city select between Play and the lobby
            TourDefinition tour = TourBuilder.EnsureTour();
            GameObject go = new GameObject("CitySelect");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = menuPanel; doc.sortingOrder = 6;
            go.AddComponent<MenuInput>();
            CitySelectScreen screen = go.AddComponent<CitySelectScreen>();
            WireMenuInput(go.GetComponent<MenuInput>());
            DrivingTestSceneBuilder.SetReference(screen, "_tour", tour);
            if (tour == null || menuPanel == null || new SerializedObject(go.GetComponent<MenuInput>()).FindProperty("_navigate").objectReferenceValue == null)
            {
                Object.DestroyImmediate(go);
                Debug.LogError("AlphaBuilder: the CitySelect prefab needs the tour, the menu panel settings and the Menu-map actions; not created.");
            }
            else Save(go, "CitySelect");
        }
        if (!Exists("SlotPicker"))
        {
            // Story 037: the slot picker between Play and the city select
            TourDefinition tour = TourBuilder.EnsureTour();
            SaveSlotSettings slots = EnsureSaveSlots();
            GameObject go = new GameObject("SlotPicker");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = menuPanel; doc.sortingOrder = 6;
            go.AddComponent<MenuInput>();
            SlotPickerScreen screen = go.AddComponent<SlotPickerScreen>();
            WireMenuInput(go.GetComponent<MenuInput>());
            DrivingTestSceneBuilder.SetReference(screen, "_tour", tour);
            DrivingTestSceneBuilder.SetReference(screen, "_slots", slots);
            if (tour == null || slots == null || menuPanel == null || new SerializedObject(go.GetComponent<MenuInput>()).FindProperty("_navigate").objectReferenceValue == null)
            {
                Object.DestroyImmediate(go);
                Debug.LogError("AlphaBuilder: the SlotPicker prefab needs the tour, the save-slot settings, the menu panel settings and the Menu-map actions; not created.");
            }
            else Save(go, "SlotPicker");
        }
        if (!Exists("MenuBackdrop")) BuildBackdrop();
        MigrateEndScreen(menuPanel);
        MigrateJoinScreen();
        MigrateTruck();
    }

    // Story 037: the number of save slots, made with its default when missing (the user's value stays)
    private static SaveSlotSettings EnsureSaveSlots()
    {
        SaveSlotSettings slots = AssetDatabase.LoadAssetAtPath<SaveSlotSettings>(SaveSlotsPath);
        if (slots != null) return slots;
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SaveSlotSettings>(), SaveSlotsPath);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<SaveSlotSettings>(SaveSlotsPath);
    }

    private static void WireMenuInput(MenuInput input)
    {
        DrivingTestSceneBuilder.SetReference(input, "_navigate", Action("Menu", "Navigate"));
        DrivingTestSceneBuilder.SetReference(input, "_submit", Action("Menu", "Submit"));
        DrivingTestSceneBuilder.SetReference(input, "_cancel", Action("Menu", "Cancel"));
    }

    private static void EnsurePanelSettings()
    {
        if (AssetDatabase.LoadAssetAtPath<PanelSettings>(MenuPanelPath) != null) return;
        AssetDatabase.CopyAsset(HudPanelPath, MenuPanelPath);
        PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(MenuPanelPath);
        panel.sortingOrder = 20;
        EditorUtility.SetDirty(panel);
        AssetDatabase.SaveAssets();
    }

    private static void MigrateEndScreen(PanelSettings menuPanel)
    {
        string path = PrefabFolder + "EndScreen.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool dirty = false;
        // [RequireComponent] adds a MenuInput when the prefab loads, so check its links rather than its presence
        MenuInput input = root.GetComponent<MenuInput>() ?? root.AddComponent<MenuInput>();
        if (new SerializedObject(input).FindProperty("_navigate").objectReferenceValue == null) { WireMenuInput(input); dirty = true; }
        UIDocument doc = root.GetComponent<UIDocument>();
        if (doc.panelSettings != menuPanel) { doc.panelSettings = menuPanel; dirty = true; }
        if (doc.sortingOrder != 13) { doc.sortingOrder = 13; dirty = true; }
        if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void MigrateJoinScreen()
    {
        string path = PrefabFolder + "JoinScreen.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        JoinScreen join = root.GetComponent<JoinScreen>();
        SerializedProperty back = new SerializedObject(join).FindProperty("_backAction");
        if (back != null && back.objectReferenceValue == null)
        {
            DrivingTestSceneBuilder.SetReference(join, "_backAction", Action("Menu", "Cancel"));
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    // The engine sound lives on a child of the truck so the truck's own components stay untouched
    private static void MigrateTruck()
    {
        string path = PrefabFolder + "GameTruck.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root.GetComponentInChildren<TruckAudio>(true) == null)
        {
            GameObject child = new GameObject("EngineAudio");
            child.transform.SetParent(root.transform, false);
            child.AddComponent<AudioSource>();
            child.AddComponent<TruckAudio>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void BuildBackdrop()
    {
        GameObject root = new GameObject("MenuBackdrop");
        Material asphalt = Mat("Asphalt"), grass = Mat("Grass"), walk = Mat("Sidewalk"), line = Mat("RoadLine", "Markings");

        Slab(root, "Road", asphalt, new Vector3(0f, -0.05f, 0f), new Vector3(14f, 0.1f, 120f));
        Slab(root, "Grass", grass, new Vector3(0f, -0.2f, 0f), new Vector3(160f, 0.1f, 160f));
        Slab(root, "WalkLeft", walk, new Vector3(-9.5f, 0f, 0f), new Vector3(5f, 0.2f, 120f));
        Slab(root, "WalkRight", walk, new Vector3(9.5f, 0f, 0f), new Vector3(5f, 0.2f, 120f));
        if (line != null) for (int i = -4; i <= 4; i++) Slab(root, "Dash" + i, line, new Vector3(0f, 0.02f, i * 7f), new Vector3(0.25f, 0.06f, 3.2f));

        GameObject truck = Place(root, "Assets/Models/pizza_truck.fbx", "Truck", new Vector3(2f, 0f, -2f), Quaternion.Euler(0f, 160f, 0f));
        Place(root, "Assets/Prefabs/Building_A.prefab", "BuildingL", new Vector3(-22f, 0f, 14f), Quaternion.Euler(0f, 90f, 0f));
        Place(root, "Assets/Prefabs/Building_B.prefab", "BuildingR", new Vector3(24f, 0f, 20f), Quaternion.Euler(0f, -90f, 0f));
        Place(root, "Assets/Prefabs/Building_C.prefab", "BuildingFar", new Vector3(-20f, 0f, 44f), Quaternion.Euler(0f, 90f, 0f));
        Place(root, "Assets/Prefabs/Tree_A.prefab", "TreeA", new Vector3(15f, 0.2f, 16f), Quaternion.identity);
        Place(root, "Assets/Prefabs/Tree_B.prefab", "TreeB", new Vector3(-12f, 0.2f, 22f), Quaternion.identity);
        Place(root, "Assets/Prefabs/StreetLamp.prefab", "Lamp", new Vector3(-8.2f, 0.2f, 8f), Quaternion.identity);
        Place(root, "Assets/Prefabs/Hydrant_A.prefab", "Hydrant", new Vector3(8.3f, 0.2f, -6f), Quaternion.identity);
        Place(root, "Assets/Prefabs/Cone_A.prefab", "ConeA", new Vector3(-4.6f, 0f, 4f), Quaternion.identity);
        Place(root, "Assets/Prefabs/Cone_B.prefab", "ConeB", new Vector3(-5.4f, 0f, 6.2f), Quaternion.Euler(0f, 40f, 0f));

        GameObject camera = new GameObject("MenuCamera");
        camera.transform.SetParent(root.transform, false);
        Camera cam = camera.AddComponent<Camera>();
        cam.fieldOfView = 38f; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.nearClipPlane = 0.3f; cam.farClipPlane = 400f;
        camera.AddComponent<AudioListener>();
        UnityEngine.Rendering.Universal.UniversalAdditionalCameraData data = camera.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        MenuCameraOrbit orbit = camera.AddComponent<MenuCameraOrbit>();
        DrivingTestSceneBuilder.SetReference(orbit, "_target", truck.transform);
        Save(root, "MenuBackdrop");
    }

    private static Material Mat(string name, string fallback = null)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + name + ".mat");
        if (m == null && fallback != null) m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + fallback + ".mat");
        return m;
    }

    private static void Slab(GameObject parent, string name, Material mat, Vector3 position, Vector3 scale)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = position; go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static GameObject Place(GameObject parent, string asset, string name, Vector3 position, Quaternion rotation)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
        if (source == null) { Debug.LogWarning("AlphaBuilder: missing " + asset); return new GameObject(name); }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.transform);
        go.name = name;
        go.transform.localPosition = position; go.transform.localRotation = rotation;
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return go;
    }

    private static void Save(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("AlphaBuilder: created " + PrefabFolder + name + ".prefab");
    }

    /// <summary>The main-menu scene: backdrop, mood light, audio, the menu itself.</summary>
    public static void BuildMenuScene()
    {
        EnsurePrefabs();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject backdrop = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "MenuBackdrop.prefab", scene);
        GameObject atmosphere = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "Atmosphere.prefab", scene);
        DrivingTestSceneBuilder.Instantiate(PrefabFolder + "AudioDirector.prefab", scene);
        GameObject runAudio = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "RunAudio.prefab", scene);
        GameObject menu = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "MainMenu.prefab", scene);
        GameObject cities = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "CitySelect.prefab", scene);
        DrivingTestSceneBuilder.SetReference(menu.GetComponent<MainMenuScreen>(), "_citySelect", cities.GetComponent<CitySelectScreen>());
        GameObject slots = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "SlotPicker.prefab", scene);
        DrivingTestSceneBuilder.SetReference(menu.GetComponent<MainMenuScreen>(), "_slotPicker", slots.GetComponent<SlotPickerScreen>());

        AtmospherePreset preset = AssetDatabase.LoadAssetAtPath<AtmospherePreset>("Assets/Data/Atmosphere/Menu.asset");
        DrivingTestSceneBuilder.SetReference(atmosphere.GetComponent<Atmosphere>(), "_preset", preset);
        SerializedObject audio = new SerializedObject(runAudio.GetComponent<RunAudio>());
        audio.FindProperty("_bed").enumValueIndex = (int)RunAudio.Bed.Menu;
        audio.ApplyModifiedPropertiesWithoutUndo();

        if (preset == null || !backdrop.GetComponentInChildren<MenuCameraOrbit>() || menu.GetComponent<MainMenuScreen>() == null
            || new SerializedObject(menu.GetComponent<MainMenuScreen>()).FindProperty("_citySelect").objectReferenceValue == null
            || new SerializedObject(cities.GetComponent<CitySelectScreen>()).FindProperty("_tour").objectReferenceValue == null
            || new SerializedObject(menu.GetComponent<MainMenuScreen>()).FindProperty("_slotPicker").objectReferenceValue == null
            || new SerializedObject(slots.GetComponent<SlotPickerScreen>()).FindProperty("_slots").objectReferenceValue == null
            || new SerializedObject(slots.GetComponent<SlotPickerScreen>()).FindProperty("_tour").objectReferenceValue == null)
        {
            Debug.LogError("AlphaBuilder: the menu scene is missing its Menu atmosphere preset, backdrop camera, menu, city select (with its tour) or slot picker (with its slot settings); scene not saved.");
            return;
        }
        EditorSceneManager.SaveScene(scene, MenuScenePath);
        Debug.Log("AlphaBuilder: built " + MenuScenePath);
    }
}
