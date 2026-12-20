using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up story 010: the truck and the street lamp wear the Blender models (Assets/Models/*.fbx).
/// Extracts the models' materials to Assets/Materials (URP Lit; the lamp lens and the truck lights come in emissive), creates WheelTuning.asset when
/// missing, and patches the prefabs: Truck (primitive Chassis/Box/Cab replaced by a Model child holding the FBX, plus the
/// WheelAnimator), GameTruck (the cook camera's cut-away layer on the roof and upper walls, the kitchen mount moved into the
/// model's box), Kitchen and KitchenShell (the interior shortened to the model's 3.35 m of floor) and StreetLamp.
/// Menu: PizzaRush/Set Up Real Models. Command line: -executeMethod RealModelsBuilder.Apply.
/// Every step patches only what is still missing, so it is safe to run again and keeps the editor's edits.
/// The visual model (Truck/Model) is separate from the gameplay hit box (RouteTuning truck size) and from the crash squash
/// and roll (they scale and turn the Truck root), so the model can be swapped again without touching the physics.
/// </summary>
public static class RealModelsBuilder
{
    private const string TruckModelPath = "Assets/Models/pizza_truck.fbx";
    private const string LampModelPath = "Assets/Models/street_lamp.fbx";
    private const string TruckPath = "Assets/Prefabs/Truck.prefab";
    private const string GameTruckPath = "Assets/Prefabs/GameTruck.prefab";
    private const string KitchenPath = "Assets/Prefabs/Kitchen.prefab";
    private const string NaplesLayoutPath = "Assets/Prefabs/Layouts/NaplesLayout.prefab";
    private const string ShellPath = "Assets/Prefabs/KitchenShell.prefab";
    private const string LampPath = "Assets/Prefabs/StreetLamp.prefab";
    private const string WheelTuningPath = "Assets/Data/WheelTuning.asset";
    private const string RouteTuningPath = "Assets/Data/RouteTuning.asset";
    private const string GameTuningPath = "Assets/Data/GameTuning.asset";

    // The Blender models face -Z in Unity (the exporter's axes): the Model child turns them 180 degrees about Y so the nose is +Z
    private static readonly Quaternion ModelTurn = Quaternion.Euler(0f, 180f, 0f);
    // The model's kitchen box (pizza_truck.py): floor top 1.05 m up; inside, 3.4 m long and 2.3 m wide, its rear wall 3.55 m behind
    // the truck origin once the model is shifted to the hit box. The kitchen's floor (Kitchen._floor) is 3.35 m long, 2.5 cm clear of each wall.
    private static readonly Vector3 OldKitchenMount = new Vector3(0f, 1.1f, -0.7f);
    private static readonly Vector3 NewKitchenMount = new Vector3(0f, 1.05f, -1.075f);
    private const float OldFloorLength = 4.5f;
    private const float FloorZMin = -2.45f;
    private const float FloorZMax = 0.9f;
    // Station centres along the kitchen's z axis (x and y are kept): bins on the left, rack / counter / oven on the right
    private static readonly (string name, float z)[] StationZ =
    {
        ("BinDough", 0.62f), ("BinSauce", 0.06f), ("BinCheese", -0.5f), ("BinPepperoni", -1.06f), ("BinMushrooms", -1.62f), ("Trash", -2.15f),
        ("Oven", 0.5f), ("Counter", -0.62f), ("Rack", -1.88f),
    };
    private const float NewCounterLength = 1.32f;

    // Parts of the model the cook's camera must not see (roof, upper walls, awning, roof sign): the driver's camera draws them
    private static readonly string[] CutAwayPrefixes = { "KitchenBox_", "Awning_", "RoofSign_", "HatchCounter" };
    private const string KeptPart = "KitchenBox_Floor";

    /// <summary>Applies every step. Returns false when one could not be done.</summary>
    [MenuItem("PizzaRush/Set Up Real Models")]
    public static bool Apply()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        DrivingTestSceneBuilder.EnsureFolder(DrivingTestSceneBuilder.MaterialFolder);
        bool ok = ExtractMaterials(TruckModelPath) && ExtractMaterials(LampModelPath);
        if (AssetDatabase.LoadAssetAtPath<WheelTuning>(WheelTuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<WheelTuning>(), WheelTuningPath);
        AssetDatabase.SaveAssets();
        ok = ok && PatchTruck() && PatchKitchen() && PatchShell() && PatchGameTruck() && PatchLamp();
        AssetDatabase.SaveAssets();
        Debug.Log("RealModelsBuilder: " + (ok ? "done" : "FAILED"));
        return ok;
    }

    // Moves the model's embedded materials to Assets/Materials as <model>_<name>.mat and remaps the model to them
    private static bool ExtractMaterials(string modelPath)
    {
        string prefix = Path.GetFileNameWithoutExtension(modelPath);
        bool changed = false;
        foreach (Material material in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().ToArray())
        {
            string target = DrivingTestSceneBuilder.MaterialFolder + "/" + prefix + "_" + material.name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(target) != null) continue;
            string error = AssetDatabase.ExtractAsset(material, target);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError("RealModelsBuilder: could not extract " + material.name + " from " + modelPath + ": " + error);
                return false;
            }
            changed = true;
        }
        // Always reimport once so the import hook (TruckModelPostprocessor) runs on the current script
        AssetDatabase.WriteImportSettingsIfDirty(modelPath);
        AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
        if (changed) Debug.Log("RealModelsBuilder: extracted the materials of " + modelPath);
        return true;
    }

    private static bool PatchTruck()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TruckModelPath);
        WheelTuning wheels = AssetDatabase.LoadAssetAtPath<WheelTuning>(WheelTuningPath);
        RouteTuning route = AssetDatabase.LoadAssetAtPath<RouteTuning>(RouteTuningPath);
        GameObject root = PrefabUtility.LoadPrefabContents(TruckPath);
        try
        {
            Transform holder = root.transform.Find("Model");
            if (holder == null)
            {
                if (model == null || route == null) return Fail(TruckPath, "the model or RouteTuning is missing");
                foreach (string placeholder in new[] { "Chassis", "Box", "Cab" })
                {
                    Transform part = root.transform.Find(placeholder);
                    if (part != null) Object.DestroyImmediate(part.gameObject);
                }
                // The model sits where the old body did: its middle on the hit box's middle (RouteTuning.truckBodyCenterZ)
                holder = new GameObject("Model").transform;
                holder.SetParent(root.transform, false);
                holder.SetLocalPositionAndRotation(new Vector3(0f, 0f, route.truckBodyCenterZ), ModelTurn);
                PrefabUtility.InstantiatePrefab(model, holder);
            }

            WheelAnimator animator = root.GetComponent<WheelAnimator>();
            if (animator == null) animator = root.AddComponent<WheelAnimator>();
            bool ok = Fill(animator, "_tuning", wheels) & Fill(animator, "_truck", root.GetComponent<TruckController>())
                & Fill(animator, "_frontLeft", Find(root, "Wheel_FL")) & Fill(animator, "_frontRight", Find(root, "Wheel_FR"))
                & Fill(animator, "_rearLeft", Find(root, "Wheel_RL")) & Fill(animator, "_rearRight", Find(root, "Wheel_RR"));
            if (!ok) return Fail(TruckPath, "a wheel link is empty");
            PrefabUtility.SaveAsPrefabAsset(root, TruckPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The interior of the kitchen shortened to the model's box (4.5 m -> 3.35 m): stations moved, the counter shortened
    private static bool PatchKitchen()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(KitchenPath);
        GameObject layout = null;
        try
        {
            Kitchen kitchen = root.GetComponent<Kitchen>();
            SerializedObject so = new SerializedObject(kitchen);
            SerializedProperty floor = so.FindProperty("_floor");
            Rect rect = floor.rectValue;
            if (!Mathf.Approximately(rect.height, OldFloorLength)) return true;   // already retuned
            floor.rectValue = new Rect(rect.x, FloorZMin, rect.width, FloorZMax - FloorZMin);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Story 020: the stations may stand in the Naples layout prefab rather than on the kitchen
            if (root.transform.Find("Counter") == null) layout = PrefabUtility.LoadPrefabContents(NaplesLayoutPath);
            Transform holder = layout != null ? layout.transform : root.transform;
            foreach ((string name, float z) in StationZ)
            {
                Transform station = holder.Find(name);
                if (station == null) return Fail(KitchenPath, "station " + name + " not found");
                Vector3 p = station.localPosition;
                station.localPosition = new Vector3(p.x, p.y, z);
            }

            Transform counter = holder.Find("Counter");
            KitchenStation counterStation = counter.GetComponent<KitchenStation>();
            SerializedObject cs = new SerializedObject(counterStation);
            SerializedProperty size = cs.FindProperty("_size");
            Vector3 old = size.vector3Value;
            float ratio = NewCounterLength / old.z;
            size.vector3Value = new Vector3(old.x, old.y, NewCounterLength);
            cs.ApplyModifiedPropertiesWithoutUndo();
            foreach (string part in new[] { "Body", "Top" })
            {
                Transform t = counter.Find(part);
                if (t == null) return Fail(KitchenPath, "counter part " + part + " not found");
                Vector3 s = t.localScale;
                t.localScale = new Vector3(s.x, s.y, s.z * ratio);
            }
            PrefabUtility.SaveAsPrefabAsset(root, KitchenPath);
            if (layout != null) PrefabUtility.SaveAsPrefabAsset(layout, NaplesLayoutPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            if (layout != null) PrefabUtility.UnloadPrefabContents(layout);
        }
    }

    // The cook camera's floor and low walls follow the kitchen's floor rect
    private static bool PatchShell()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform floor = root.transform.Find("Floor");
            if (floor == null) return Fail(ShellPath, "no Floor part");
            if (!Mathf.Approximately(floor.localScale.z, OldFloorLength)) return true;
            float length = FloorZMax - FloorZMin, middle = (FloorZMin + FloorZMax) / 2f;
            foreach (string name in new[] { "Floor", "WallLeft", "WallRight" })
            {
                Transform t = root.transform.Find(name);
                t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y, middle);
                t.localScale = new Vector3(t.localScale.x, t.localScale.y, length);
            }
            Transform back = root.transform.Find("WallBack"), front = root.transform.Find("WallFront");
            back.localPosition = new Vector3(back.localPosition.x, back.localPosition.y, FloorZMin - back.localScale.z / 2f);
            front.localPosition = new Vector3(front.localPosition.x, front.localPosition.y, FloorZMax + front.localScale.z / 2f);
            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // GameTruck: the roof and upper walls on the cut-away layer, the kitchen mounted on the model's floor
    private static bool PatchGameTruck()
    {
        GameTuning game = AssetDatabase.LoadAssetAtPath<GameTuning>(GameTuningPath);
        if (game == null) return Fail(GameTruckPath, GameTuningPath + " is missing");
        GameObject root = PrefabUtility.LoadPrefabContents(GameTruckPath);
        try
        {
            Transform mount = root.transform.Find("KitchenMount");
            if (mount == null) return Fail(GameTruckPath, "no KitchenMount");
            if ((mount.localPosition - OldKitchenMount).sqrMagnitude < 1e-6f) mount.localPosition = NewKitchenMount;
            foreach (Transform t in root.transform.Find("Model").GetComponentsInChildren<Transform>(true))
            {
                bool away = t.name != KeptPart && CutAwayPrefixes.Any(prefix => t.name.StartsWith(prefix));
                if (away && t.gameObject.layer != game.cutAwayLayer) t.gameObject.layer = game.cutAwayLayer;
            }
            PrefabUtility.SaveAsPrefabAsset(root, GameTruckPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool PatchLamp()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(LampModelPath);
        GameObject root = PrefabUtility.LoadPrefabContents(LampPath);
        try
        {
            if (root.transform.Find("Model") != null) return true;
            if (model == null) return Fail(LampPath, "the lamp model is missing");
            foreach (string placeholder in new[] { "Pole", "Head" })
            {
                Transform part = root.transform.Find(placeholder);
                if (part != null) Object.DestroyImmediate(part.gameObject);
            }
            Transform holder = new GameObject("Model").transform;
            holder.SetParent(root.transform, false);
            holder.localRotation = ModelTurn;
            PrefabUtility.InstantiatePrefab(model, holder);
            PrefabUtility.SaveAsPrefabAsset(root, LampPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform Find(GameObject root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    private static bool Fail(string path, string reason)
    {
        Debug.LogError("RealModelsBuilder: " + reason + " for " + path + "; prefab not saved.");
        return false;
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

/// <summary>
/// Import fix for pizza_truck.fbx: the wheel parts (tyre, hub, cap) come out of the exporter offset from their wheel
/// pivot, floating away from the axle. They are put back on the pivot, so the pivot can spin and steer them.
/// A model with its parts already on the pivots is not changed.
/// </summary>
public class TruckModelPostprocessor : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    private void OnPostprocessModel(GameObject root)
    {
        if (assetPath != "Assets/Models/pizza_truck.fbx") return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.parent != null && t.parent.name.StartsWith("Wheel_")) t.localPosition = Vector3.zero;
    }
}
