using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up story 013: the monkey cook. Creates Assets/Data/CookCharacterTuning.asset, and, only when Assets/Models/cook_monkey.fbx exists
/// and has every part the script drives, extracts its Cook_* materials (to Assets/Materials as Prop_Cook_*.mat, URP Lit, like the props),
/// creates the CookMonkey prefab (the FBX turned 180 degrees about Y like the other Blender models, so its front is +Z) and patches the
/// existing Cook prefab: the placeholder primitives under its Model child (Body, Head, Hat, Nose, Kerchief) are replaced by the CookMonkey
/// instance and a CookCharacter component is added with its links. The Cook prefab's CookController, links and the Model child are not
/// touched (the cook has no colliders; collision uses the cook's radius), so gameplay is unchanged.
/// Each step patches only what is missing, so it is safe to run again and keeps the editor's edits. Without the FBX it only creates the tuning
/// asset and returns true. Menu: PizzaRush/Set Up Cook Character. Also called by KitchenSceneBuilder.CreateKitchenPrefabs
/// (so Create Kitchen Prefabs, Create Game Prefabs and Build Game Scene all apply it). Command line: -executeMethod CookCharacterBuilder.Apply.
/// </summary>
public static class CookCharacterBuilder
{
    private const string ModelPath = "Assets/Models/cook_monkey.fbx";
    private const string TuningPath = "Assets/Data/CookCharacterTuning.asset";
    private const string MonkeyPath = "Assets/Prefabs/CookMonkey.prefab";
    private const string CookPath = "Assets/Prefabs/Cook.prefab";

    // The parts the model must have, as named in the story; the Blender models face -Z in Unity so the holder turns them round
    private static readonly string[] RequiredParts =
    {
        "Body", "Head", "Hat", "Ear_L", "Ear_R", "Arm_L", "Arm_R", "Leg_L", "Leg_R", "Tail_1", "Tail_2", "Tail_3", "HandAnchor_R",
    };
    private static readonly string[] Placeholders = { "Body", "Head", "Hat", "Nose", "Kerchief" };
    private static readonly Quaternion ModelTurn = Quaternion.Euler(0f, 180f, 0f);

    /// <summary>Applies every step. Returns false when one could not be done (a missing FBX is not a failure: nothing is changed).</summary>
    [MenuItem("PizzaRush/Set Up Cook Character")]
    public static bool Apply()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        if (AssetDatabase.LoadAssetAtPath<CookCharacterTuning>(TuningPath) == null)
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CookCharacterTuning>(), TuningPath);
            Debug.Log("CookCharacterBuilder: created " + TuningPath);
        }
        AssetDatabase.SaveAssets();

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.Log("CookCharacterBuilder: " + ModelPath + " does not exist yet; the cook keeps its placeholder look. Run PizzaRush/Set Up Cook Character again once it is imported.");
            return true;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CookPath) == null)
        {
            Debug.LogError("CookCharacterBuilder: " + CookPath + " is missing (run PizzaRush/Create Kitchen Prefabs first).");
            return false;
        }
        if (!CheckParts(model)) return false;

        DrivingTestSceneBuilder.EnsureFolder(DrivingTestSceneBuilder.MaterialFolder);
        bool ok = PropModelsBuilder.ExtractMaterials(ModelPath) && PropModelsBuilder.FixMaterials();
        AssetDatabase.SaveAssets();
        ok = ok && CreateMonkey(model) && PatchCook();
        AssetDatabase.SaveAssets();
        Debug.Log("CookCharacterBuilder: " + (ok ? "done" : "FAILED"));
        return ok;
    }

    private static bool CheckParts(GameObject model)
    {
        HashSet<string> names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
        string[] missing = RequiredParts.Where(n => !names.Contains(n)).ToArray();
        if (missing.Length > 0)
        {
            Debug.LogError("CookCharacterBuilder: " + ModelPath + " lacks the parts " + string.Join(", ", missing) + "; nothing was changed.");
            return false;
        }
        return true;
    }

    // CookMonkey: the character frame (root) holding the FBX, turned so its front is +Z
    private static bool CreateMonkey(GameObject model)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MonkeyPath) != null) return true;
        GameObject root = new GameObject("CookMonkey");
        Transform holder = new GameObject("Holder").transform;
        holder.SetParent(root.transform, false);
        holder.localRotation = ModelTurn;
        PrefabUtility.InstantiatePrefab(model, holder);
        PrefabUtility.SaveAsPrefabAsset(root, MonkeyPath);
        Object.DestroyImmediate(root);
        Debug.Log("CookCharacterBuilder: created " + MonkeyPath);
        return AssetDatabase.LoadAssetAtPath<GameObject>(MonkeyPath) != null;
    }

    // The Cook prefab: the monkey in place of the primitives, and the CookCharacter component with its links
    private static bool PatchCook()
    {
        GameObject monkey = AssetDatabase.LoadAssetAtPath<GameObject>(MonkeyPath);
        CookCharacterTuning tuning = AssetDatabase.LoadAssetAtPath<CookCharacterTuning>(TuningPath);
        GameObject root = PrefabUtility.LoadPrefabContents(CookPath);
        try
        {
            CookController controller = root.GetComponent<CookController>();
            Transform model = controller != null ? new SerializedObject(controller).FindProperty("_model").objectReferenceValue as Transform : null;
            if (monkey == null || tuning == null || controller == null || model == null)
                return Fail("the monkey prefab, the tuning, the CookController or its Model link is missing");

            Transform frame = model.Find("CookMonkey");
            if (frame == null)
            {
                foreach (string placeholder in Placeholders)
                {
                    Transform part = model.Find(placeholder);
                    if (part != null) Object.DestroyImmediate(part.gameObject);
                }
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(monkey, model);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                frame = instance.transform;
            }

            CookCharacter character = root.GetComponent<CookCharacter>();
            if (character == null) character = root.AddComponent<CookCharacter>();
            SerializedObject so = new SerializedObject(character);
            Fill(so, "_tuning", tuning);
            Fill(so, "_controller", controller);
            Fill(so, "_frame", frame);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (so.FindProperty("_tuning").objectReferenceValue == null || so.FindProperty("_controller").objectReferenceValue == null
                || so.FindProperty("_frame").objectReferenceValue == null)
                return Fail("a CookCharacter link is empty");

            PrefabUtility.SaveAsPrefabAsset(root, CookPath);
            Debug.Log("CookCharacterBuilder: patched " + CookPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Sets an empty link; leaves a link someone already set
    private static void Fill(SerializedObject so, string property, Object value)
    {
        SerializedProperty p = so.FindProperty(property);
        if (p.objectReferenceValue == null) p.objectReferenceValue = value;
    }

    private static bool Fail(string reason)
    {
        Debug.LogError("CookCharacterBuilder: " + reason + " for " + CookPath + "; prefab not saved.");
        return false;
    }
}
