using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the story-001 driving test scene and its data asset without hand-editing Unity YAML.
/// Menu: PizzaRush/Build Driving Test Scene.
/// Command line: -executeMethod DrivingTestSceneBuilder.BuildDrivingTestScene.
/// Idempotent: the scene is rebuilt from an empty scene and overwritten; existing assets are reused.
/// </summary>
public static class DrivingTestSceneBuilder
{
    private const string TuningPath = "Assets/Data/TruckTuning.asset";
    private const string ScenePath = "Assets/Scenes/DrivingTest.unity";
    private const string MaterialFolder = "Assets/Materials";
    private const float RoadWidth = 10.8f;
    private const float StripLength = 2000f;
    private const float GravelWidth = 40f;

    /// <summary>Creates the tuning asset if missing and builds and saves the driving test scene.</summary>
    [MenuItem("PizzaRush/Build Driving Test Scene")]
    public static void BuildDrivingTestScene()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Scenes");
        EnsureFolder(MaterialFolder);

        TruckTuning tuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath);
        if (tuning == null)
        {
            tuning = ScriptableObject.CreateInstance<TruckTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
        }

        Material asphalt = GetMaterial("Asphalt", new Color(0.2f, 0.2f, 0.22f));
        Material gravel = GetMaterial("Gravel", new Color(0.62f, 0.55f, 0.42f));
        Material cab = GetMaterial("TruckCab", new Color(0.85f, 0.15f, 0.12f));
        Material box = GetMaterial("TruckBox", new Color(0.95f, 0.92f, 0.85f));

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Ground: gravel strip with the asphalt strip slightly above it, both starting behind the truck
        float centerZ = StripLength / 2f - 100f;
        CreateStrip("Gravel", gravel, new Vector3(0f, -0.1f, centerZ), new Vector3(GravelWidth, 0.2f, StripLength));
        CreateStrip("Asphalt", asphalt, new Vector3(0f, -0.09f, centerZ), new Vector3(RoadWidth, 0.2f, StripLength));

        // Reload right before linking, so a stale reference never reaches the scene
        tuning = AssetDatabase.LoadAssetAtPath<TruckTuning>(TuningPath);

        GameObject road = new GameObject("Road");
        StraightRoadSurface roadSurface = road.AddComponent<StraightRoadSurface>();

        // Placeholder truck: root at ground level, facing +Z
        GameObject truck = new GameObject("Truck");
        CreatePart("Chassis", truck.transform, box, new Vector3(0f, 0.9f, -0.6f), new Vector3(2.4f, 0.4f, 6.4f));
        CreatePart("Box", truck.transform, box, new Vector3(0f, 2.1f, -1.4f), new Vector3(2.4f, 2.2f, 4.2f));
        CreatePart("Cab", truck.transform, cab, new Vector3(0f, 1.7f, 1.8f), new Vector3(2.4f, 1.6f, 1.8f));
        TruckController controller = truck.AddComponent<TruckController>();
        SerializedObject truckSo = new SerializedObject(controller);
        truckSo.FindProperty("_tuning").objectReferenceValue = tuning;
        truckSo.FindProperty("_roadSource").objectReferenceValue = roadSurface;
        truckSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        ChaseCamera chase = cameraObject.AddComponent<ChaseCamera>();
        SerializedObject cameraSo = new SerializedObject(chase);
        cameraSo.FindProperty("_tuning").objectReferenceValue = tuning;
        cameraSo.FindProperty("_truck").objectReferenceValue = controller;
        cameraSo.ApplyModifiedPropertiesWithoutUndo();
        cameraObject.transform.position = new Vector3(0f, tuning.cameraUp, -tuning.cameraBack);

        AssetDatabase.SaveAssets();
        if (!EditorUtility.IsPersistent(tuning)
            || new SerializedObject(controller).FindProperty("_tuning").objectReferenceValue == null
            || new SerializedObject(chase).FindProperty("_tuning").objectReferenceValue == null)
        {
            Debug.LogError("DrivingTestSceneBuilder: TruckTuning is not linked to " + TuningPath + "; scene not saved. Run the builder again.");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("DrivingTestSceneBuilder: could not save " + ScenePath);
            return;
        }
        Debug.Log("DrivingTestSceneBuilder: built " + ScenePath);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Standard")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreateStrip(string name, Material material, Vector3 position, Vector3 scale)
    {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = name;
        strip.transform.position = position;
        strip.transform.localScale = scale;
        strip.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreatePart(string name, Transform parent, Material material, Vector3 localPosition, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
