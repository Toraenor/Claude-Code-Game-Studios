using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Creates the story 008 assets and prefabs: DeliveryTuning.asset, Beacon (the tall marker, no script), DeliveryRun and
/// DeliveryHud, and the story 012 ones: CustomerTuning.asset, HandoffBox and Customer (the four customer_*.fbx models). Each is
/// created only when missing, so edits made to it in the editor are kept; a DeliveryRun prefab made before story 012 only gets
/// its empty customer link filled. Called by
/// GameSceneBuilder (menu PizzaRush/Build Game Scene); safe to run again.
/// </summary>
public static class DeliveryBuilder
{
    private const string TuningPath = "Assets/Data/DeliveryTuning.asset";
    private const string CustomerTuningPath = "Assets/Data/CustomerTuning.asset";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string ModelFolder = "Assets/Models/";
    private const string UnlitShaderName = "Universal Render Pipeline/Unlit";
    // The beam is tall enough to be seen over the tallest buildings (CityTuning.buildingHeightMax)
    private const float BeamHeight = 140f;
    private const float BeamWidth = 1.6f;
    private const float ZoneThickness = 0.04f;
    private static readonly Color BeaconColor = new Color(1f, 0.25f, 0.55f);

    /// <summary>Creates every missing story-008 asset and prefab. Returns false if one could not be made.</summary>
    public static bool CreateDeliveryPrefabs()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        if (AssetDatabase.LoadAssetAtPath<DeliveryTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DeliveryTuning>(), TuningPath);
        AssetDatabase.SaveAssets();
        if (AssetDatabase.LoadAssetAtPath<CustomerTuning>(CustomerTuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CustomerTuning>(), CustomerTuningPath);
        AssetDatabase.SaveAssets();
        bool ok = CreateBeacon() && CreateHandoffBox() && CreateCustomer() && CreateRun() && PatchRunCustomer() && CreateHud();
        AssetDatabase.SaveAssets();
        return ok;
    }

    private static bool CreateBeacon()
    {
        if (Exists("Beacon")) return true;
        Material material = GetUnlit("BeaconBeam", BeaconColor);
        if (material == null) return false;
        GameObject root = new GameObject("Beacon");
        Part("Beam", PrimitiveType.Cylinder, root.transform, material, new Vector3(0f, BeamHeight / 2f, 0f), new Vector3(BeamWidth, BeamHeight / 2f, BeamWidth));
        Part("Cap", PrimitiveType.Sphere, root.transform, material, new Vector3(0f, BeamHeight, 0f), new Vector3(8f, 8f, 8f));
        // The zone on the ground: the run scales it to the tuning's zone radius
        Part("Zone", PrimitiveType.Cylinder, root.transform, material, new Vector3(0f, ZoneThickness, 0f), new Vector3(20f, ZoneThickness / 2f, 20f));
        return SavePlain(root, "Beacon");
    }

    private static bool CreateRun()
    {
        if (Exists("DeliveryRun")) return true;
        GameObject root = new GameObject("DeliveryRun");
        DeliveryRun run = root.AddComponent<DeliveryRun>();
        DrivingTestSceneBuilder.SetReference(run, "_tuning", AssetDatabase.LoadAssetAtPath<DeliveryTuning>(TuningPath));
        DrivingTestSceneBuilder.SetReference(run, "_beaconPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Beacon.prefab"));
        DrivingTestSceneBuilder.SetReference(run, "_customerPrefab", LoadCustomer());
        // _city and _kitchen are scene links, set on the instance by the scene
        return SaveChecked(root, "DeliveryRun", run, "_tuning", "_beaconPrefab");
    }

    private static Customer LoadCustomer()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Customer.prefab");
        return prefab != null ? prefab.GetComponent<Customer>() : null;
    }

    // The pizza box that flies from the truck to the customer: the kitchen's box look, no script
    private static bool CreateHandoffBox()
    {
        if (Exists("HandoffBox")) return true;
        Material material = DrivingTestSceneBuilder.GetMaterial("PizzaBox", new Color(0.82f, 0.66f, 0.43f));
        if (material == null) return false;
        GameObject root = new GameObject("HandoffBox");
        Part("Box", PrimitiveType.Cube, root.transform, material, Vector3.zero, new Vector3(0.5f, 0.08f, 0.44f));
        return SavePlain(root, "HandoffBox");
    }

    // The customer: the Customer component with its tuning and box, and one Model child per customer FBX (turned to face +Z like the other models)
    private static bool CreateCustomer()
    {
        if (Exists("Customer")) return true;
        string[] letters = { "a", "b", "c", "d" };
        foreach (string l in letters)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "customer_" + l + ".fbx") == null)
            {
                Debug.LogError("DeliveryBuilder: " + ModelFolder + "customer_" + l + ".fbx is missing or did not import (run tools/blender/build.sh customer_" + l + "); Customer prefab not created.");
                return false;
            }
        bool ok = true;
        foreach (string l in letters) ok &= PropModelsBuilder.ExtractMaterials(ModelFolder + "customer_" + l + ".fbx");
        ok = ok && PropModelsBuilder.FixMaterials();
        AssetDatabase.SaveAssets();
        if (!ok) return false;

        GameObject root = new GameObject("Customer");
        Customer customer = root.AddComponent<Customer>();
        GameObject[] holders = new GameObject[letters.Length];
        for (int i = 0; i < letters.Length; i++)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "customer_" + letters[i] + ".fbx");
            Transform holder = new GameObject("Model_" + letters[i].ToUpperInvariant()).transform;
            holder.SetParent(root.transform, false);
            holder.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PrefabUtility.InstantiatePrefab(model, holder);
            holders[i] = holder.gameObject;
        }
        DrivingTestSceneBuilder.SetReference(customer, "_tuning", AssetDatabase.LoadAssetAtPath<CustomerTuning>(CustomerTuningPath));
        DrivingTestSceneBuilder.SetReference(customer, "_boxPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "HandoffBox.prefab"));
        SerializedObject so = new SerializedObject(customer);
        SerializedProperty list = so.FindProperty("_models");
        list.arraySize = holders.Length;
        for (int i = 0; i < holders.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = holders[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return SaveChecked(root, "Customer", customer, "_tuning", "_boxPrefab");
    }

    // A DeliveryRun prefab made before story 012 has no customer link: fill it, leave everything else as the user left it
    private static bool PatchRunCustomer()
    {
        string path = PrefabFolder + "DeliveryRun.prefab";
        Customer customer = LoadCustomer();
        if (customer == null || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return false;
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            SerializedObject so = new SerializedObject(contents.GetComponent<DeliveryRun>());
            SerializedProperty link = so.FindProperty("_customerPrefab");
            if (link.objectReferenceValue != null) return true;
            link.objectReferenceValue = customer;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            Debug.Log("DeliveryBuilder: linked the customer prefab into " + path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static bool CreateHud()
    {
        if (Exists("DeliveryHud")) return true;
        GameObject root = new GameObject("DeliveryHud");
        UIDocument document = root.AddComponent<UIDocument>();
        document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        DeliveryHud hud = root.AddComponent<DeliveryHud>();
        if (document.panelSettings == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("DeliveryBuilder: " + PanelSettingsPath + " is missing; DeliveryHud prefab not created.");
            return false;
        }
        // _run and _camera are scene links, set on the instance by the scene
        return SaveChecked(root, "DeliveryHud", hud);
    }

    private static Material GetUnlit(string name, Color color)
    {
        string path = DrivingTestSceneBuilder.MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader unlit = Shader.Find(UnlitShaderName);
        if (unlit == null)
        {
            Debug.LogError("DeliveryBuilder: shader '" + UnlitShaderName + "' not found. Install URP and run PizzaRush/Set Up URP first.");
            return null;
        }
        material = new Material(unlit);
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Part(string name, PrimitiveType type, Transform parent, Material material, Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }

    private static bool Exists(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab") != null;

    private static bool SaveChecked(GameObject root, string name, Object component, params string[] required)
    {
        string[] missing = required.Where(p => new SerializedObject(component).FindProperty(p).objectReferenceValue == null).ToArray();
        if (missing.Length > 0)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("DeliveryBuilder: could not link " + string.Join(", ", missing) + " for " + name + "; prefab not created.");
            return false;
        }
        return SavePlain(root, name);
    }

    private static bool SavePlain(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(root);
        Debug.Log("DeliveryBuilder: created " + PrefabFolder + name + ".prefab");
        return true;
    }
}
