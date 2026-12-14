using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Builds the prefabs for story 002 (hazards, three cars, decor, Route, DriverHud), RouteTuning.asset
/// and the RouteTest scene, without hand-editing Unity YAML.
/// Menus: PizzaRush/Create Route Prefabs, PizzaRush/Build Route Test Scene.
/// Command line: -executeMethod RouteSceneBuilder.BuildRouteTestScene.
/// Each prefab and asset is created only when missing, so edits made to it in the editor are kept.
/// The scene holds only prefab instances (plus a plain light); scene-to-scene links
/// (route to truck, truck to road, camera to truck, HUD to run) are the only overrides it sets.
/// Reuses the Truck and DriverCamera prefabs of story 001 (DrivingTestSceneBuilder).
/// </summary>
public static class RouteSceneBuilder
{
    private const string TuningPath = "Assets/Data/RouteTuning.asset";
    private const string TruckTuningPath = "Assets/Data/TruckTuning.asset";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string RuntimeThemePath = "Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string ScenePath = "Assets/Scenes/RouteTest.unity";
    private static readonly Vector2Int HudReferenceResolution = new Vector2Int(1280, 720);

    /// <summary>Creates every missing story-002 asset and prefab. Returns false if one could not be made.</summary>
    [MenuItem("PizzaRush/Create Route Prefabs")]
    public static bool CreateRoutePrefabs()
    {
        if (!DrivingTestSceneBuilder.CreatePrefabs()) return false;
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        DrivingTestSceneBuilder.EnsureFolder("Assets/Prefabs");
        if (AssetDatabase.LoadAssetAtPath<RouteTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<RouteTuning>(), TuningPath);
        if (AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath) == null)
        {
            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(RuntimeThemePath);
            if (theme == null)
            {
                Debug.LogError("RouteSceneBuilder: UI Toolkit runtime theme missing at " + RuntimeThemePath + "; the HUD text would not render. Create one with Assets > Create > UI Toolkit > Default Runtime Theme File.");
                return false;
            }
            PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = HudReferenceResolution;
            AssetDatabase.CreateAsset(panel, PanelSettingsPath);
        }

        bool ok = CreatePothole() && CreateSpeedBump() && CreateCone() && CreateOil() && CreateRamp()
            && CreateCar("Sedan", CarKind.Sedan) && CreateCar("Van", CarKind.Van) && CreateCar("Tractor", CarKind.Tractor)
            && CreateDecor() && CreateRoute() && CreateHud();
        AssetDatabase.SaveAssets();
        // The Blender models of story 011: variant prefabs and the Route prefab's variant lists
        return ok && PropModelsBuilder.Apply() && CrashChaosBuilder.Apply();
    }

    /// <summary>Builds and saves the route test scene from prefab instances.</summary>
    [MenuItem("PizzaRush/Build Route Test Scene")]
    public static void BuildRouteTestScene()
    {
        if (!CreateRoutePrefabs()) return;
        DrivingTestSceneBuilder.EnsureFolder("Assets/Scenes");

        // Opening a new scene unloads assets no scene uses yet, so every asset is loaded after it
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Storybook look: sun, sky, ambient, fog and grade all come from the Atmosphere prefab (art bible, Section 2)
        DrivingTestSceneBuilder.Instantiate("Assets/Prefabs/Atmosphere.prefab", scene);

        GameObject route = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "Route.prefab", scene);
        GameObject truck = DrivingTestSceneBuilder.Instantiate("Assets/Prefabs/Truck.prefab", scene);
        GameObject camera = DrivingTestSceneBuilder.Instantiate("Assets/Prefabs/DriverCamera.prefab", scene);
        GameObject hud = DrivingTestSceneBuilder.Instantiate(PrefabFolder + "DriverHud.prefab", scene);
        RouteTuning routeTuning = AssetDatabase.LoadAssetAtPath<RouteTuning>(TuningPath);
        TruckTuning truckTuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TruckTuningPath);

        RouteBuilder builder = route.GetComponent<RouteBuilder>();
        TruckController controller = truck.GetComponent<TruckController>();
        ChaseCamera chase = camera.GetComponent<ChaseCamera>();
        DrivingTestSceneBuilder.SetReference(builder, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(controller, "_roadSource", builder);
        DrivingTestSceneBuilder.SetReference(chase, "_truck", controller);
        DrivingTestSceneBuilder.SetReference(hud.GetComponent<DriverHud>(), "_run", route.GetComponent<RouteRun>());

        // Start on the road centre, facing along the road
        float startX = RouteBuilder.CenterXAt(routeTuning, 0f);
        float startSlope = RouteBuilder.CenterXAt(routeTuning, 0.5f) - RouteBuilder.CenterXAt(routeTuning, -0.5f);
        float startYaw = Mathf.Atan(startSlope) * Mathf.Rad2Deg;
        truck.transform.SetPositionAndRotation(new Vector3(startX, 0f, 0f), Quaternion.Euler(0f, startYaw, 0f));
        Vector3 back = Quaternion.Euler(0f, startYaw, 0f) * Vector3.back * truckTuning.cameraBack;
        camera.transform.position = truck.transform.position + back + Vector3.up * truckTuning.cameraUp;

        if (!Linked(builder, "_truck") || !Linked(controller, "_roadSource") || !Linked(chase, "_truck") || !Linked(chase, "_tuning")
            || !Linked(hud.GetComponent<DriverHud>(), "_run") || !Linked(route.GetComponent<RouteRun>(), "_route"))
        {
            Debug.LogError("RouteSceneBuilder: a scene link is missing (route truck, truck road, camera truck or tuning, HUD run); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("RouteSceneBuilder: could not save " + ScenePath);
            return;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("RouteSceneBuilder: built " + ScenePath);
    }

    // ---- Hazards ----

    private static bool CreatePothole()
    {
        string path = PrefabFolder + "Pothole.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("Pothole");
        Part("Hole", PrimitiveType.Cylinder, root.transform, Mat("Pothole", new Color(0.06f, 0.05f, 0.05f)), new Vector3(0f, 0.045f, 0f), new Vector3(2.2f, 0.01f, 2.2f));
        Part("Rim", PrimitiveType.Cylinder, root.transform, Mat("PotholeRim", new Color(0.13f, 0.12f, 0.12f)), new Vector3(0f, 0.04f, 0f), new Vector3(2.7f, 0.01f, 2.7f));
        return Save(root, path, root.AddComponent<Pothole>());
    }

    private static bool CreateSpeedBump()
    {
        string path = PrefabFolder + "SpeedBump.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("SpeedBump");
        Transform body = Part("Body", PrimitiveType.Cube, root.transform, Mat("SpeedBump", new Color(0.95f, 0.78f, 0.12f)), new Vector3(0f, 0.06f, 0f), new Vector3(10.8f, 0.12f, 0.9f));
        SpeedBump bump = root.AddComponent<SpeedBump>();
        DrivingTestSceneBuilder.SetReference(bump, "_body", body);
        return Save(root, path, bump, "_body");
    }

    private static bool CreateCone()
    {
        string path = PrefabFolder + "Cone.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("Cone");
        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        Material orange = Mat("ConeOrange", new Color(1f, 0.45f, 0.08f));
        Part("Base", PrimitiveType.Cube, visual, Mat("ConeBase", new Color(0.15f, 0.15f, 0.15f)), new Vector3(0f, 0.03f, 0f), new Vector3(0.55f, 0.06f, 0.55f));
        Part("Body", PrimitiveType.Cylinder, visual, orange, new Vector3(0f, 0.4f, 0f), new Vector3(0.3f, 0.35f, 0.3f));
        Part("Band", PrimitiveType.Cylinder, visual, Mat("ConeBand", new Color(0.96f, 0.96f, 0.92f)), new Vector3(0f, 0.45f, 0f), new Vector3(0.32f, 0.05f, 0.32f));
        Cone cone = root.AddComponent<Cone>();
        DrivingTestSceneBuilder.SetReference(cone, "_visual", visual);
        return Save(root, path, cone, "_visual");
    }

    private static bool CreateOil()
    {
        string path = PrefabFolder + "OilSlick.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("OilSlick");
        Part("Slick", PrimitiveType.Cylinder, root.transform, Mat("Oil", new Color(0.1f, 0.06f, 0.2f)), new Vector3(0f, 0.05f, 0f), new Vector3(4.4f, 0.01f, 3.6f));
        return Save(root, path, root.AddComponent<OilSlick>());
    }

    private static bool CreateRamp()
    {
        string path = PrefabFolder + "Ramp.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("Ramp");
        root.AddComponent<MeshFilter>();
        root.AddComponent<MeshRenderer>().sharedMaterial = Mat("Ramp", new Color(0.85f, 0.45f, 0.15f));
        return Save(root, path, root.AddComponent<Ramp>());
    }

    // ---- Cars: each kind has its own model, forward is +z ----

    private static bool CreateCar(string name, CarKind kind)
    {
        string path = PrefabFolder + name + ".prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject(name);
        Material paint = Mat("CarPaint", Color.white);
        Material glass = Mat("CarGlass", new Color(0.15f, 0.2f, 0.28f));
        Material tyre = Mat("Tyre", new Color(0.08f, 0.08f, 0.08f));
        List<Renderer> tinted = new List<Renderer>();

        if (kind == CarKind.Sedan)
        {
            tinted.Add(Part("Body", PrimitiveType.Cube, root.transform, paint, new Vector3(0f, 0.65f, 0f), new Vector3(1.9f, 0.7f, 4.2f)).GetComponent<Renderer>());
            Part("Cabin", PrimitiveType.Cube, root.transform, glass, new Vector3(0f, 1.2f, -0.2f), new Vector3(1.6f, 0.55f, 2.1f));
            Wheels(root.transform, tyre, 0.95f, new[] { 1.3f, -1.3f }, 0.35f);
        }
        else if (kind == CarKind.Van)
        {
            tinted.Add(Part("Body", PrimitiveType.Cube, root.transform, paint, new Vector3(0f, 1.25f, 0f), new Vector3(2.1f, 1.9f, 5.2f)).GetComponent<Renderer>());
            Part("Windscreen", PrimitiveType.Cube, root.transform, glass, new Vector3(0f, 1.55f, 2.45f), new Vector3(1.9f, 0.7f, 0.4f));
            Wheels(root.transform, tyre, 1.05f, new[] { 1.7f, -1.7f }, 0.4f);
        }
        else
        {
            tinted.Add(Part("Hood", PrimitiveType.Cube, root.transform, paint, new Vector3(0f, 1.0f, 1.0f), new Vector3(1.4f, 0.9f, 1.8f)).GetComponent<Renderer>());
            tinted.Add(Part("Cab", PrimitiveType.Cube, root.transform, paint, new Vector3(0f, 1.7f, -0.5f), new Vector3(1.5f, 1.3f, 1.4f)).GetComponent<Renderer>());
            Part("Exhaust", PrimitiveType.Cylinder, root.transform, tyre, new Vector3(0.5f, 2.0f, 1.4f), new Vector3(0.15f, 0.6f, 0.15f));
            Part("Seat", PrimitiveType.Cube, root.transform, glass, new Vector3(0f, 1.95f, -0.8f), new Vector3(0.7f, 0.2f, 0.6f));
            Wheels(root.transform, tyre, 1.05f, new[] { -1.1f }, 0.9f);
            Wheels(root.transform, tyre, 0.95f, new[] { 1.3f }, 0.45f);
        }

        TrafficCar car = root.AddComponent<TrafficCar>();
        SerializedObject so = new SerializedObject(car);
        so.FindProperty("_kind").enumValueIndex = (int)kind;
        SerializedProperty list = so.FindProperty("_tinted");
        list.arraySize = tinted.Count;
        for (int i = 0; i < tinted.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = tinted[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return Save(root, path, car, "_tinted");
    }

    // Wheels left and right of the car centre, one pair per z; the wheel is a cylinder lying on its side
    private static void Wheels(Transform parent, Material tyre, float x, float[] zs, float radius)
    {
        foreach (float z in zs)
            foreach (float side in new[] { -1f, 1f })
            {
                Transform wheel = Part("Wheel", PrimitiveType.Cylinder, parent, tyre, new Vector3(side * x, radius, z), new Vector3(radius * 2f, 0.15f, radius * 2f));
                wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
    }

    // ---- Decor (no scripts of ours) ----

    private static bool CreateDecor()
    {
        if (!Exists(PrefabFolder + "Tree.prefab"))
        {
            GameObject tree = new GameObject("Tree");
            Part("Trunk", PrimitiveType.Cylinder, tree.transform, Mat("Bark", new Color(0.4f, 0.27f, 0.16f)), new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 1.2f, 0.5f));
            Part("Leaves", PrimitiveType.Sphere, tree.transform, Mat("Leaves", new Color(0.25f, 0.55f, 0.22f)), new Vector3(0f, 3.4f, 0f), new Vector3(3.2f, 3.2f, 3.2f));
            if (!SavePlain(tree, PrefabFolder + "Tree.prefab")) return false;
        }
        if (!Exists(PrefabFolder + "Bush.prefab"))
        {
            GameObject bush = new GameObject("Bush");
            Part("Leaves", PrimitiveType.Sphere, bush.transform, Mat("BushGreen", new Color(0.35f, 0.62f, 0.25f)), new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1.0f, 1.6f));
            if (!SavePlain(bush, PrefabFolder + "Bush.prefab")) return false;
        }
        if (!Exists(PrefabFolder + "HayBale.prefab"))
        {
            GameObject hay = new GameObject("HayBale");
            Transform roll = Part("Roll", PrimitiveType.Cylinder, hay.transform, Mat("Hay", new Color(0.88f, 0.74f, 0.3f)), new Vector3(0f, 0.7f, 0f), new Vector3(1.4f, 0.7f, 1.4f));
            roll.localRotation = Quaternion.Euler(0f, 0f, 90f);
            if (!SavePlain(hay, PrefabFolder + "HayBale.prefab")) return false;
        }
        return true;
    }

    // ---- Route and HUD ----

    private static bool CreateRoute()
    {
        string path = PrefabFolder + "Route.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("Route");
        MeshFilter gravel = RoadPart("Gravel", root.transform, Mat("Gravel", new Color(0.62f, 0.55f, 0.42f)));
        MeshFilter asphalt = RoadPart("Asphalt", root.transform, Mat("Asphalt", new Color(0.2f, 0.2f, 0.22f)));
        MeshFilter markings = RoadPart("Markings", root.transform, Mat("RoadLine", new Color(0.97f, 0.95f, 0.89f)));
        MeshFilter dark = RoadPart("FinishDark", root.transform, Mat("FinishDark", new Color(0.11f, 0.07f, 0.09f)));
        MeshFilter fence = RoadPart("Fence", root.transform, Mat("Fence", new Color(0.72f, 0.75f, 0.78f)));
        Transform ground = Part("Ground", PrimitiveType.Cube, root.transform, Mat("Grass", new Color(0.47f, 0.53f, 0.34f)), new Vector3(0f, -0.03f, 0f), new Vector3(1000f, 0.02f, 1000f));

        Transform arch = new GameObject("FinishArch").transform;
        arch.SetParent(root.transform, false);
        Material archMat = Mat("Arch", new Color(0.9f, 0.2f, 0.15f));
        Part("PostLeft", PrimitiveType.Cube, arch, archMat, new Vector3(-6.2f, 3f, 0f), new Vector3(0.7f, 6f, 0.7f));
        Part("PostRight", PrimitiveType.Cube, arch, archMat, new Vector3(6.2f, 3f, 0f), new Vector3(0.7f, 6f, 0.7f));
        Part("Beam", PrimitiveType.Cube, arch, archMat, new Vector3(0f, 6f, 0f), new Vector3(13.1f, 1.2f, 0.8f));

        RouteBuilder builder = root.AddComponent<RouteBuilder>();
        RouteRun run = root.AddComponent<RouteRun>();
        DrivingTestSceneBuilder.SetReference(builder, "_tuning", AssetDatabase.LoadAssetAtPath<RouteTuning>(TuningPath));
        DrivingTestSceneBuilder.SetReference(builder, "_potholePrefab", LoadPrefab<Pothole>("Pothole"));
        DrivingTestSceneBuilder.SetReference(builder, "_speedBumpPrefab", LoadPrefab<SpeedBump>("SpeedBump"));
        DrivingTestSceneBuilder.SetReference(builder, "_conePrefab", LoadPrefab<Cone>("Cone"));
        DrivingTestSceneBuilder.SetReference(builder, "_oilPrefab", LoadPrefab<OilSlick>("OilSlick"));
        DrivingTestSceneBuilder.SetReference(builder, "_rampPrefab", LoadPrefab<Ramp>("Ramp"));
        DrivingTestSceneBuilder.SetReference(builder, "_sedanPrefab", LoadPrefab<TrafficCar>("Sedan"));
        DrivingTestSceneBuilder.SetReference(builder, "_vanPrefab", LoadPrefab<TrafficCar>("Van"));
        DrivingTestSceneBuilder.SetReference(builder, "_tractorPrefab", LoadPrefab<TrafficCar>("Tractor"));
        DrivingTestSceneBuilder.SetReference(builder, "_gravel", gravel);
        DrivingTestSceneBuilder.SetReference(builder, "_asphalt", asphalt);
        DrivingTestSceneBuilder.SetReference(builder, "_markings", markings);
        DrivingTestSceneBuilder.SetReference(builder, "_finishDark", dark);
        DrivingTestSceneBuilder.SetReference(builder, "_fence", fence);
        DrivingTestSceneBuilder.SetReference(builder, "_finishArch", arch);
        DrivingTestSceneBuilder.SetReference(builder, "_ground", ground);
        DrivingTestSceneBuilder.SetReference(run, "_route", builder);

        SerializedObject so = new SerializedObject(builder);
        SerializedProperty decor = so.FindProperty("_decorPrefabs");
        string[] decorNames = { "Tree", "Bush", "HayBale" };
        decor.arraySize = decorNames.Length;
        for (int i = 0; i < decorNames.Length; i++)
            decor.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + decorNames[i] + ".prefab");
        so.ApplyModifiedPropertiesWithoutUndo();

        // _truck is a scene link, set on the instance by the scene that uses the route
        return Save(root, path, builder, "_tuning", "_potholePrefab", "_speedBumpPrefab", "_conePrefab", "_oilPrefab", "_rampPrefab",
            "_sedanPrefab", "_vanPrefab", "_tractorPrefab", "_decorPrefabs", "_gravel", "_asphalt", "_markings", "_finishDark", "_fence",
            "_finishArch", "_ground");
    }

    private static bool CreateHud()
    {
        string path = PrefabFolder + "DriverHud.prefab";
        if (Exists(path)) return true;
        GameObject root = new GameObject("DriverHud");
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (document.panelSettings == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("RouteSceneBuilder: " + PanelSettingsPath + " is missing; DriverHud prefab not created.");
            return false;
        }
        // _run is a scene link, set on the instance by the scene that uses the HUD
        return Save(root, path, root.AddComponent<DriverHud>());
    }

    // ---- Helpers ----

    private static MeshFilter RoadPart(string name, Transform parent, Material material)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        return part.AddComponent<MeshFilter>();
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

    private static T LoadPrefab<T>(string name) where T : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
        return prefab != null ? prefab.GetComponent<T>() : null;
    }

    private static bool Exists(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;

    private static bool Linked(Object target, string property)
    {
        SerializedProperty p = new SerializedObject(target).FindProperty(property);
        return p != null && p.objectReferenceValue != null;
    }

    private static bool Save(GameObject root, string path, Object component, params string[] required)
    {
        string[] missing = required.Where(name =>
        {
            SerializedProperty p = new SerializedObject(component).FindProperty(name);
            return p == null || (p.isArray ? p.arraySize == 0 || p.GetArrayElementAtIndex(0).objectReferenceValue == null : p.objectReferenceValue == null);
        }).ToArray();
        if (missing.Length > 0)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("RouteSceneBuilder: could not link " + string.Join(", ", missing) + " for " + path + "; prefab not created.");
            return false;
        }
        return SavePlain(root, path);
    }

    private static bool SavePlain(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("RouteSceneBuilder: created " + path);
        return true;
    }
}
