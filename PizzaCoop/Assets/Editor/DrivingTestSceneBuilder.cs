using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the prefabs for story 001 (Truck, Road, DriverCamera) and the driving test scene,
/// without hand-editing Unity YAML.
/// Menus: PizzaRush/Create Prefabs, PizzaRush/Build Driving Test Scene.
/// Command line: -executeMethod DrivingTestSceneBuilder.BuildDrivingTestScene.
/// Each prefab is created only when missing, so edits made to it in the editor are kept.
/// The scene holds only prefab instances (plus a plain light); scene-to-scene links
/// (truck to road, camera to truck) are the only overrides it sets.
/// </summary>
public static class DrivingTestSceneBuilder
{
    private const string TuningPath = "Assets/Data/TruckTuning.asset";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";
    private const string TruckPrefabPath = "Assets/Prefabs/Truck.prefab";
    private const string RoadPrefabPath = "Assets/Prefabs/Road.prefab";
    private const string CameraPrefabPath = "Assets/Prefabs/DriverCamera.prefab";
    private const string ScenePath = "Assets/Scenes/DrivingTest.unity";
    internal const string MaterialFolder = "Assets/Materials";
    private const float StripLength = 2000f;
    private const float GravelWidth = 40f;

    /// <summary>Creates every missing story-001 prefab. Returns false if one could not be made.</summary>
    [MenuItem("PizzaRush/Create Prefabs")]
    public static bool CreatePrefabs()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(MaterialFolder);
        if (AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<TruckTuning>(), TuningPath);

        return CreateTruckPrefab() && CreateRoadPrefab() && CreateCameraPrefab();
    }

    /// <summary>Builds and saves the driving test scene from prefab instances.</summary>
    [MenuItem("PizzaRush/Build Driving Test Scene")]
    public static void BuildDrivingTestScene()
    {
        if (!CreatePrefabs()) return;
        EnsureFolder("Assets/Scenes");

        // Opening a new scene unloads assets no scene uses yet, so every asset is loaded after it
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject road = Instantiate(RoadPrefabPath, scene);
        GameObject truck = Instantiate(TruckPrefabPath, scene);
        GameObject camera = Instantiate(CameraPrefabPath, scene);
        TruckTuning tuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath);

        // Scene links are the only overrides
        TruckController controller = truck.GetComponent<TruckController>();
        SetReference(controller, "_roadSource", road.GetComponent<StraightRoadSurface>());
        ChaseCamera chase = camera.GetComponent<ChaseCamera>();
        SetReference(chase, "_truck", controller);
        camera.transform.position = new Vector3(0f, tuning.cameraUp, -tuning.cameraBack);

        if (new SerializedObject(controller).FindProperty("_roadSource").objectReferenceValue == null
            || new SerializedObject(chase).FindProperty("_truck").objectReferenceValue == null
            || new SerializedObject(chase).FindProperty("_tuning").objectReferenceValue == null)
        {
            Debug.LogError("DrivingTestSceneBuilder: a scene link is missing (truck road, camera truck or camera tuning); scene not saved.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("DrivingTestSceneBuilder: could not save " + ScenePath);
            return;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("DrivingTestSceneBuilder: built " + ScenePath);
    }

    private static bool CreateTruckPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TruckPrefabPath) != null) return true;

        TruckTuning tuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath);
        InputActionReference[] actions = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>().ToArray();
        InputActionReference Action(string name) => actions.FirstOrDefault(a => a.action != null && a.action.name == name);
        Material cab = GetMaterial("TruckCab", new Color(0.85f, 0.15f, 0.12f));
        Material box = GetMaterial("TruckBox", new Color(0.95f, 0.92f, 0.85f));

        // Placeholder truck: root at ground level, facing +Z
        GameObject truck = new GameObject("Truck");
        CreatePart("Chassis", truck.transform, box, new Vector3(0f, 0.9f, -0.6f), new Vector3(2.4f, 0.4f, 6.4f), false);
        CreatePart("Box", truck.transform, box, new Vector3(0f, 2.1f, -1.4f), new Vector3(2.4f, 2.2f, 4.2f), false);
        CreatePart("Cab", truck.transform, cab, new Vector3(0f, 1.7f, 1.8f), new Vector3(2.4f, 1.6f, 1.8f), false);
        TruckController controller = truck.AddComponent<TruckController>();
        SetReference(controller, "_tuning", tuning);
        SetReference(controller, "_steerAction", Action("Steer"));
        SetReference(controller, "_gasAction", Action("Gas"));
        SetReference(controller, "_brakeAction", Action("Brake"));
        SetReference(controller, "_resetAction", Action("Reset"));

        return SavePrefab(truck, TruckPrefabPath, controller, "_tuning", "_steerAction", "_gasAction", "_brakeAction", "_resetAction");
    }

    private static bool CreateRoadPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RoadPrefabPath) != null) return true;

        Material asphalt = GetMaterial("Asphalt", new Color(0.2f, 0.2f, 0.22f));
        Material gravel = GetMaterial("Gravel", new Color(0.62f, 0.55f, 0.42f));

        // Straight test road: the asphalt matches the surface's half width, gravel either side
        GameObject road = new GameObject("Road");
        StraightRoadSurface surface = road.AddComponent<StraightRoadSurface>();
        float centerZ = StripLength / 2f - 100f;
        CreatePart("Gravel", road.transform, gravel, new Vector3(0f, -0.1f, centerZ), new Vector3(GravelWidth, 0.2f, StripLength), true);
        CreatePart("Asphalt", road.transform, asphalt, new Vector3(0f, -0.09f, centerZ), new Vector3(surface.HalfWidth * 2f, 0.2f, StripLength), true);

        return SavePrefab(road, RoadPrefabPath, null);
    }

    private static bool CreateCameraPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath) != null) return true;

        GameObject cameraObject = new GameObject("DriverCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        ChaseCamera chase = cameraObject.AddComponent<ChaseCamera>();
        SetReference(chase, "_tuning", AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath));

        // _truck is a scene link, set on the instance by the scene that uses the camera
        return SavePrefab(cameraObject, CameraPrefabPath, chase, "_tuning");
    }

    private static bool SavePrefab(GameObject root, string path, Object component, params string[] required)
    {
        string[] missing = component == null ? new string[0]
            : required.Where(p => new SerializedObject(component).FindProperty(p).objectReferenceValue == null).ToArray();
        if (missing.Length > 0)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("DrivingTestSceneBuilder: could not link " + string.Join(", ", missing) + " for " + path
                + " (check " + TuningPath + " and the Driver map in " + ControlsPath + "); prefab not created.");
            return false;
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("DrivingTestSceneBuilder: created " + path);
        return true;
    }

    internal static GameObject Instantiate(string prefabPath, Scene scene)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
    }

    internal static void SetReference(Object target, string property, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    internal static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader lit = Shader.Find(UrpSetup.LitShaderName);
        if (lit == null)
        {
            Debug.LogError("DrivingTestSceneBuilder: shader '" + UrpSetup.LitShaderName + "' not found. Install URP and run PizzaRush/Set Up URP first.");
            return null;
        }
        material = new Material(lit);
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    internal static void CreatePart(string name, Transform parent, Material material, Vector3 localPosition, Vector3 scale, bool keepCollider)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
