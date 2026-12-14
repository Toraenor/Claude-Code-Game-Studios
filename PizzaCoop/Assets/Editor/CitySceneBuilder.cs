using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the prefabs for story 007 (Building looks, StreetLamp, Hydrant, City), CityTuning.asset and the City
/// scene (the city + truck with the kitchen + both cameras + order board + cook prompt + join screen), without
/// hand-editing Unity YAML. Menus: PizzaRush/Create City Prefabs, PizzaRush/Build City Scene.
/// Command line: -executeMethod CitySceneBuilder.BuildCityScene.
/// Each prefab and asset is created only when missing, so edits made to it in the editor are kept.
/// The scene holds only prefab instances (plus a plain light); scene links are its only overrides.
/// Reuses the prefabs of the route (hazards, cars, Tree) and of the game scene (truck, kitchen, cameras, HUD parts).
/// </summary>
public static class CitySceneBuilder
{
    private const string TuningPath = "Assets/Data/CityTuning.asset";
    private const string RouteTuningPath = "Assets/Data/RouteTuning.asset";
    private const string CrashTuningPath = "Assets/Data/CrashTuning.asset";
    private const string TruckTuningPath = "Assets/Data/TruckTuning.asset";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string ScenePath = "Assets/Scenes/City.unity";
    private static readonly (string name, Color color)[] BuildingLooks =
    {
        ("BuildingBrick", new Color(0.62f, 0.33f, 0.27f)), ("BuildingSand", new Color(0.78f, 0.7f, 0.55f)),
        ("BuildingGrey", new Color(0.55f, 0.58f, 0.62f)), ("BuildingBlue", new Color(0.38f, 0.5f, 0.66f)),
    };

    /// <summary>Creates every missing story-007 asset and prefab (and those of the route and the game it builds on). Returns false if one could not be made.</summary>
    [MenuItem("PizzaRush/Create City Prefabs")]
    public static bool CreateCityPrefabs()
    {
        if (!RouteSceneBuilder.CreateRoutePrefabs() || !GameSceneBuilder.CreateGamePrefabs()) return false;
        if (AssetDatabase.LoadAssetAtPath<CityTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CityTuning>(), TuningPath);
        AssetDatabase.SaveAssets();

        foreach ((string name, Color color) in BuildingLooks)
            if (!Exists(name) && !CreateBuilding(name, color)) return false;
        // The boundary wall: a plain stretched box in a dark, dusty brown that sits back behind the street palette
        if (!Exists("BoundaryWall") && !CreateBuilding("BoundaryWall", new Color(0.34f, 0.29f, 0.26f))) return false;
        bool ok = CreateLamp() && CreateHydrant() && CreateCity();
        AssetDatabase.SaveAssets();
        // The Blender models of story 011: variant prefabs, and the City prefab's lists (patched only where empty)
        return ok && PropModelsBuilder.Apply();
    }

    /// <summary>Builds and saves the City scene from prefab instances, and adds it to the build.</summary>
    [MenuItem("PizzaRush/Build City Scene")]
    public static void BuildCityScene()
    {
        if (!CreateCityPrefabs()) return;
        DrivingTestSceneBuilder.EnsureFolder("Assets/Scenes");

        // Opening a new scene unloads assets no scene uses yet, so every asset is loaded after it
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Storybook look: sun, sky, ambient, fog and grade all come from the Atmosphere prefab (art bible, Section 2)
        DrivingTestSceneBuilder.Instantiate("Assets/Prefabs/Atmosphere.prefab", scene);

        GameObject city = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "City.prefab", scene);
        GameObject truck = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "GameTruck.prefab", scene);
        GameObject driverCamera = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "DriverCamera.prefab", scene);
        GameObject board = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "SplitOrderBoard.prefab", scene);
        GameObject prompt = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "CookPrompt.prefab", scene);
        GameObject join = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "JoinScreen.prefab", scene);
        GameObject gauge = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "KitchenSwayGauge.prefab", scene);
        GameObject endScreen = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "EndScreen.prefab", scene);
        GameObject gameRun = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "GameRun.prefab", scene);
        GameObject split = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "SplitScreenSetup.prefab", scene);
        CityTuning cityTuning = AssetDatabase.LoadAssetAtPath<CityTuning>(TuningPath);
        RouteTuning routeTuning = AssetDatabase.LoadAssetAtPath<RouteTuning>(RouteTuningPath);
        TruckTuning truckTuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TruckTuningPath);

        CityBuilder builder = city.GetComponent<CityBuilder>();
        CityRun run = city.GetComponent<CityRun>();
        TruckController controller = truck.GetComponent<TruckController>();
        ChaseCamera chase = driverCamera.GetComponent<ChaseCamera>();
        Kitchen kitchen = truck.GetComponentInChildren<Kitchen>();
        KitchenPhysics kitchenPhysics = kitchen != null ? kitchen.GetComponent<KitchenPhysics>() : null;
        KitchenSwayGauge swayGauge = gauge.GetComponent<KitchenSwayGauge>();
        CookController cook = truck.GetComponentInChildren<CookController>();
        Camera cookCamera = truck.GetComponentInChildren<Camera>();
        OrderBoard orderBoard = board.GetComponent<OrderBoard>();
        CookPrompt cookPrompt = prompt.GetComponent<CookPrompt>();
        GameRun gameRunComponent = gameRun.GetComponent<GameRun>();
        SplitScreenSetup splitSetup = split.GetComponent<SplitScreenSetup>();

        DrivingTestSceneBuilder.SetReference(builder, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(controller, "_roadSource", builder);
        DrivingTestSceneBuilder.SetReference(chase, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(orderBoard, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(cookPrompt, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(cookPrompt, "_camera", cookCamera);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_join", join.GetComponent<JoinScreen>());
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_cook", cook);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_run", run);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_kitchen", kitchen);
        DrivingTestSceneBuilder.SetReference(gameRunComponent, "_endScreen", endScreen.GetComponent<EndScreen>());
        DrivingTestSceneBuilder.SetReference(swayGauge, "_physics", kitchenPhysics);
        DrivingTestSceneBuilder.SetReference(splitSetup, "_cookCamera", cookCamera);
        DrivingTestSceneBuilder.SetReference(splitSetup, "_driverCamera", driverCamera.GetComponent<Camera>());
        SetList(splitSetup, "_cookDocuments", board.GetComponent<UIDocument>(), prompt.GetComponent<UIDocument>());
        SetList(splitSetup, "_driverDocuments", gauge.GetComponent<UIDocument>());

        // Start in the right-hand lane of a street, facing +Z
        Vector2 start = new CityLayout(cityTuning, routeTuning, 1, 1).Start;
        truck.transform.SetPositionAndRotation(new Vector3(start.x, 0f, start.y), Quaternion.identity);
        driverCamera.transform.position = truck.transform.position + Vector3.back * truckTuning.cameraBack + Vector3.up * truckTuning.cameraUp;

        if (!HandlingBuilder.AddRushHud(scene)) return;
        if (!Linked(builder, "_truck") || !Linked(controller, "_roadSource") || !Linked(chase, "_truck") || !Linked(chase, "_tuning")
            || !Linked(run, "_city") || kitchen == null || cook == null || cookCamera == null
            || !Linked(orderBoard, "_kitchen") || !Linked(cookPrompt, "_kitchen") || !Linked(cookPrompt, "_camera")
            || !Linked(gameRunComponent, "_join") || !Linked(gameRunComponent, "_truck") || !Linked(gameRunComponent, "_cook") || !Linked(gameRunComponent, "_run")
            || !Linked(gameRunComponent, "_kitchen") || !Linked(gameRunComponent, "_endScreen") || !Linked(swayGauge, "_physics")
            || !Linked(splitSetup, "_cookCamera") || !Linked(splitSetup, "_driverCamera") || !Linked(splitSetup, "_tuning"))
        {
            Debug.LogError("CitySceneBuilder: a scene link is missing (city truck, truck road, camera truck, game run links, kitchen, board, prompt or split-screen links); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("CitySceneBuilder: could not save " + ScenePath);
            return;
        }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("CitySceneBuilder: built " + ScenePath);
    }

    // ---- Prefabs (no scripts of ours except City) ----

    // A unit cube: the city stretches it to the building's footprint and height
    private static bool CreateBuilding(string name, Color color)
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = name;
        Object.DestroyImmediate(root.GetComponent<Collider>());
        root.GetComponent<Renderer>().sharedMaterial = DrivingTestSceneBuilder.GetMaterial(name, color);
        return SavePlain(root, name);
    }

    private static bool CreateLamp()
    {
        if (Exists("StreetLamp")) return true;
        GameObject root = new GameObject("StreetLamp");
        Part("Pole", PrimitiveType.Cylinder, root.transform, "LampPole", new Color(0.25f, 0.27f, 0.3f), new Vector3(0f, 3f, 0f), new Vector3(0.2f, 3f, 0.2f));
        Part("Head", PrimitiveType.Sphere, root.transform, "LampLight", new Color(1f, 0.92f, 0.6f), new Vector3(0f, 6.2f, 0f), new Vector3(0.7f, 0.5f, 0.7f));
        return SavePlain(root, "StreetLamp");
    }

    private static bool CreateHydrant()
    {
        if (Exists("Hydrant")) return true;
        GameObject root = new GameObject("Hydrant");
        Part("Body", PrimitiveType.Cylinder, root.transform, "HydrantRed", new Color(0.85f, 0.15f, 0.12f), new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f));
        return SavePlain(root, "Hydrant");
    }

    private static bool CreateCity()
    {
        string path = PrefabFolder + "City.prefab";
        if (Exists("City")) return true;
        CityTuning tuning = AssetDatabase.LoadAssetAtPath<CityTuning>(TuningPath);
        GameObject root = new GameObject("City");
        MeshFilter sidewalk = GroundPart("Sidewalk", root.transform, "Sidewalk", new Color(0.62f, 0.6f, 0.57f));
        MeshFilter asphalt = GroundPart("Asphalt", root.transform, "Asphalt", new Color(0.2f, 0.2f, 0.22f));
        MeshFilter park = GroundPart("Park", root.transform, "ParkGrass", new Color(0.44f, 0.50f, 0.31f));
        MeshFilter pathPart = GroundPart("Path", root.transform, "ParkPath", new Color(0.8f, 0.72f, 0.55f));
        MeshFilter canal = GroundPart("Canal", root.transform, "Canal", new Color(0.30f, 0.50f, 0.50f));
        MeshFilter markings = GroundPart("Markings", root.transform, "RoadLine", new Color(0.97f, 0.95f, 0.89f));
        Part("Ground", PrimitiveType.Cube, root.transform, "Grass", new Color(0.47f, 0.53f, 0.34f), new Vector3(tuning.SizeX / 2f, -0.03f, tuning.SizeZ / 2f), new Vector3(1500f, 0.02f, 1500f));

        CityBuilder builder = root.AddComponent<CityBuilder>();
        CityRun run = root.AddComponent<CityRun>();
        DrivingTestSceneBuilder.SetReference(builder, "_tuning", tuning);
        DrivingTestSceneBuilder.SetReference(builder, "_routeTuning", AssetDatabase.LoadAssetAtPath<RouteTuning>(RouteTuningPath));
        DrivingTestSceneBuilder.SetReference(builder, "_crash", AssetDatabase.LoadAssetAtPath<CrashTuning>(CrashTuningPath));
        DrivingTestSceneBuilder.SetReference(builder, "_potholePrefab", LoadPrefab<Pothole>("Pothole"));
        DrivingTestSceneBuilder.SetReference(builder, "_speedBumpPrefab", LoadPrefab<SpeedBump>("SpeedBump"));
        DrivingTestSceneBuilder.SetReference(builder, "_conePrefab", LoadPrefab<Cone>("Cone"));
        DrivingTestSceneBuilder.SetReference(builder, "_oilPrefab", LoadPrefab<OilSlick>("OilSlick"));
        DrivingTestSceneBuilder.SetReference(builder, "_rampPrefab", LoadPrefab<Ramp>("Ramp"));
        DrivingTestSceneBuilder.SetReference(builder, "_sedanPrefab", LoadPrefab<TrafficCar>("Sedan"));
        DrivingTestSceneBuilder.SetReference(builder, "_vanPrefab", LoadPrefab<TrafficCar>("Van"));
        DrivingTestSceneBuilder.SetReference(builder, "_tractorPrefab", LoadPrefab<TrafficCar>("Tractor"));
        DrivingTestSceneBuilder.SetReference(builder, "_treePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Tree.prefab"));
        DrivingTestSceneBuilder.SetReference(builder, "_sidewalk", sidewalk);
        DrivingTestSceneBuilder.SetReference(builder, "_asphalt", asphalt);
        DrivingTestSceneBuilder.SetReference(builder, "_park", park);
        DrivingTestSceneBuilder.SetReference(builder, "_path", pathPart);
        DrivingTestSceneBuilder.SetReference(builder, "_canal", canal);
        DrivingTestSceneBuilder.SetReference(builder, "_markings", markings);
        DrivingTestSceneBuilder.SetReference(run, "_city", builder);
        SetPrefabList(builder, "_buildingPrefabs", BuildingLooks.Select(b => b.name).ToArray());
        SetPrefabList(builder, "_furniturePrefabs", "StreetLamp", "Hydrant");
        // The boundary wall is a plain stretched box (never a building model)
        DrivingTestSceneBuilder.SetReference(builder, "_wallPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "BoundaryWall.prefab"));

        // _truck is a scene link, set on the instance by the scene that uses the city
        string[] required = { "_tuning", "_routeTuning", "_crash", "_potholePrefab", "_speedBumpPrefab", "_conePrefab", "_oilPrefab", "_rampPrefab", "_sedanPrefab", "_vanPrefab",
            "_tractorPrefab", "_buildingPrefabs", "_wallPrefab", "_treePrefab", "_furniturePrefabs", "_sidewalk", "_asphalt", "_park", "_path", "_canal", "_markings" };
        string[] missing = required.Where(name =>
        {
            SerializedProperty p = new SerializedObject(builder).FindProperty(name);
            if (p == null) return true;
            if (!p.isArray) return p.objectReferenceValue == null;
            // Every element of a prefab list must be set
            if (p.arraySize == 0) return true;
            for (int i = 0; i < p.arraySize; i++)
                if (p.GetArrayElementAtIndex(i).objectReferenceValue == null) return true;
            return false;
        }).ToArray();
        if (missing.Length > 0)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("CitySceneBuilder: could not link " + string.Join(", ", missing) + " for " + path + "; prefab not created.");
            return false;
        }
        return SavePlain(root, "City");
    }

    // ---- Helpers ----

    private static MeshFilter GroundPart(string name, Transform parent, string material, Color color)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshRenderer>().sharedMaterial = DrivingTestSceneBuilder.GetMaterial(material, color);
        return part.AddComponent<MeshFilter>();
    }

    private static void Part(string name, PrimitiveType type, Transform parent, string material, Color color, Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = DrivingTestSceneBuilder.GetMaterial(material, color);
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }

    private static T LoadPrefab<T>(string name) where T : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
        return prefab != null ? prefab.GetComponent<T>() : null;
    }

    private static void SetPrefabList(Object target, string property, params string[] prefabNames) =>
        SetList(target, property, prefabNames.Select(n => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + n + ".prefab")).ToArray());

    private static void SetList(Object target, string property, params Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(property);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool Exists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab") != null;

    private static bool Linked(Object target, string property)
    {
        if (target == null) return false;
        SerializedProperty p = new SerializedObject(target).FindProperty(property);
        return p != null && p.objectReferenceValue != null;
    }

    private static bool SavePlain(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("CitySceneBuilder: created " + PrefabFolder + name + ".prefab");
        return true;
    }
}
