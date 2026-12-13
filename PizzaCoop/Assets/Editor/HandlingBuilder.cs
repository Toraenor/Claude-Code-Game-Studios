using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Sets up story 009: creates HandlingTuning.asset when missing, adds the RushMeter component to the Truck prefab
/// when missing, and links the tuning, the meter and the Handbrake and Boost input actions into the prefab
/// without overwriting anything already set. Also updates the driver line of the JoinScreen prefab.
/// Menu: PizzaRush/Set Up Nervous Handling. Command line: -executeMethod HandlingBuilder.Apply.
/// Safe to run again.
/// </summary>
public static class HandlingBuilder
{
    private const string TuningPath = "Assets/Data/HandlingTuning.asset";
    private const string TruckPath = "Assets/Prefabs/Truck.prefab";
    private const string JoinPath = "Assets/Prefabs/JoinScreen.prefab";
    private const string RushHudPath = "Assets/Prefabs/RushHud.prefab";
    private const string PanelSettingsPath = "Assets/Data/HudPanelSettings.asset";
    private const string CityScenePath = "Assets/Scenes/City.unity";
    private const string ControlsPath = "Assets/Input/PizzaRushControls.inputactions";

    /// <summary>Creates the asset and links the Truck prefab. Returns false when a link could not be made.</summary>
    [MenuItem("PizzaRush/Set Up Nervous Handling")]
    public static bool Apply()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        if (AssetDatabase.LoadAssetAtPath<HandlingTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<HandlingTuning>(), TuningPath);
        AssetDatabase.SaveAssets();
        HandlingTuning tuning = AssetDatabase.LoadAssetAtPath<HandlingTuning>(TuningPath);
        InputActionReference[] actions = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).OfType<InputActionReference>().ToArray();
        InputActionReference Action(string name) => actions.FirstOrDefault(a => a.action != null && a.action.actionMap.name == "Driver" && a.action.name == name);

        GameObject root = PrefabUtility.LoadPrefabContents(TruckPath);
        bool ok;
        try
        {
            TruckController truck = root.GetComponent<TruckController>();
            RushMeter rush = root.GetComponent<RushMeter>();
            if (rush == null) rush = root.AddComponent<RushMeter>();
            ok = Fill(truck, "_handling", tuning) & Fill(truck, "_rush", rush) & Fill(rush, "_handling", tuning)
                & Fill(truck, "_handbrakeAction", Action("Handbrake")) & Fill(truck, "_boostAction", Action("Boost"));
            if (ok) PrefabUtility.SaveAsPrefabAsset(root, TruckPath);
            else Debug.LogError("HandlingBuilder: a link is missing for " + TruckPath + "; prefab not saved.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The join screen prefab overrides the hint text, so it is updated here
        GameObject join = PrefabUtility.LoadPrefabContents(JoinPath);
        try
        {
            SerializedObject so = new SerializedObject(join.GetComponent<JoinScreen>());
            SerializedProperty lines = so.FindProperty("_controlLines");
            if (lines.arraySize > 0 && !lines.GetArrayElementAtIndex(0).stringValue.Contains("handbrake"))
            {
                lines.GetArrayElementAtIndex(0).stringValue = "Driver: arrows, R-Shift handbrake, R-Ctrl boost (or left stick + triggers, LB handbrake, RB boost)";
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(join, JoinPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(join);
        }
        AssetDatabase.SaveAssets();

        // The city has no route HUD: it gets the Rush bar alone
        Scene city = EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Single);
        ok &= AddRushHud(city) && EditorSceneManager.SaveScene(city);
        Debug.Log("HandlingBuilder: " + (ok ? "done" : "FAILED"));
        return ok;
    }

    /// <summary>
    /// Adds the RushHud prefab (created when missing) to a scene that has a truck with a RushMeter and a SplitScreenSetup,
    /// links the meter and lists the HUD on the driver's half of the screen. Does nothing when the scene has one already.
    /// </summary>
    internal static bool AddRushHud(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        if (roots.Any(r => r.GetComponentInChildren<RushHud>(true) != null)) return true;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RushHudPath) == null)
        {
            GameObject made = new GameObject("RushHud");
            UIDocument document = made.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            made.AddComponent<RushHud>();
            if (document.panelSettings == null)
            {
                Object.DestroyImmediate(made);
                Debug.LogError("HandlingBuilder: " + PanelSettingsPath + " is missing; RushHud prefab not created.");
                return false;
            }
            PrefabUtility.SaveAsPrefabAsset(made, RushHudPath);
            Object.DestroyImmediate(made);
        }

        RushMeter rush = roots.Select(r => r.GetComponentInChildren<RushMeter>(true)).FirstOrDefault(m => m != null);
        SplitScreenSetup split = roots.Select(r => r.GetComponentInChildren<SplitScreenSetup>(true)).FirstOrDefault(m => m != null);
        if (rush == null || split == null)
        {
            Debug.LogError("HandlingBuilder: the scene has no truck RushMeter or SplitScreenSetup; RushHud not added.");
            return false;
        }
        GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RushHudPath), scene);
        DrivingTestSceneBuilder.SetReference(hud.GetComponent<RushHud>(), "_rush", rush);

        SerializedObject so = new SerializedObject(split);
        SerializedProperty list = so.FindProperty("_driverDocuments");
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = hud.GetComponent<UIDocument>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // Sets an empty link; leaves a link someone already set. Returns whether the link is set afterwards.
    private static bool Fill(Object component, string property, Object value)
    {
        if (component == null || value == null) return false;
        SerializedObject so = new SerializedObject(component);
        SerializedProperty p = so.FindProperty(property);
        if (p.objectReferenceValue == null)
        {
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return p.objectReferenceValue != null;
    }
}
