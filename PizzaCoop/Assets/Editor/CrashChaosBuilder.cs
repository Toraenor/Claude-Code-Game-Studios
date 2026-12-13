using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the story-006 assets (CrashTuning.asset, CrashDebris.prefab) when missing and links them into the
/// existing Truck, DriverCamera and Route prefabs, without overwriting anything already set there.
/// Menu: PizzaRush/Set Up Crash Chaos. Command line: -executeMethod CrashChaosBuilder.Apply.
/// Safe to run again: it only fills empty links and adds the CrashFeedback component when missing.
/// </summary>
public static class CrashChaosBuilder
{
    private const string TuningPath = "Assets/Data/CrashTuning.asset";
    private const string DebrisPath = "Assets/Prefabs/CrashDebris.prefab";
    private const string TruckPath = "Assets/Prefabs/Truck.prefab";
    private const string CameraPath = "Assets/Prefabs/DriverCamera.prefab";
    private const string RoutePath = "Assets/Prefabs/Route.prefab";

    /// <summary>Creates the missing crash assets and links them into the prefabs. Returns false on a failure.</summary>
    [MenuItem("PizzaRush/Set Up Crash Chaos")]
    public static bool Apply()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        DrivingTestSceneBuilder.EnsureFolder("Assets/Prefabs");
        if (AssetDatabase.LoadAssetAtPath<CrashTuning>(TuningPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CrashTuning>(), TuningPath);
        AssetDatabase.SaveAssets();
        CrashTuning tuning = AssetDatabase.LoadAssetAtPath<CrashTuning>(TuningPath);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(DebrisPath) == null && !CreateDebris()) return false;
        MakeTransparent(AssetDatabase.LoadAssetAtPath<Material>(DrivingTestSceneBuilder.MaterialFolder + "/CrashDebris.mat"));
        ParticleSystem debris = AssetDatabase.LoadAssetAtPath<GameObject>(DebrisPath).GetComponent<ParticleSystem>();

        bool ok = Patch(TruckPath, root =>
        {
            TruckController truck = root.GetComponent<TruckController>();
            CrashFeedback feedback = root.GetComponent<CrashFeedback>();
            if (feedback == null) feedback = root.AddComponent<CrashFeedback>();
            return Fill(truck, "_crash", tuning) & Fill(feedback, "_crash", tuning) & Fill(feedback, "_debrisPrefab", debris);
        });
        ok &= Patch(CameraPath, root => Fill(root.GetComponent<ChaseCamera>(), "_crash", tuning));
        ok &= Patch(RoutePath, root => Fill(root.GetComponent<RouteBuilder>(), "_crash", tuning));
        AssetDatabase.SaveAssets();
        return ok;
    }

    // A small burst: grey, yellow and orange chips that fly out, fall and fade
    private static bool CreateDebris()
    {
        GameObject root = new GameObject("CrashDebris");
        ParticleSystem system = root.AddComponent<ParticleSystem>();
        ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            Object.DestroyImmediate(root);
            Debug.LogError("CrashChaosBuilder: shader 'Universal Render Pipeline/Particles/Unlit' not found; CrashDebris prefab not created.");
            return false;
        }
        DrivingTestSceneBuilder.EnsureFolder(DrivingTestSceneBuilder.MaterialFolder);
        string materialPath = DrivingTestSceneBuilder.MaterialFolder + "/CrashDebris.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        MakeTransparent(material);
        renderer.sharedMaterial = material;

        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1f);   // scaled by the speed multiplier at each crash
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 2f;
        main.maxParticles = 200;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.8f, 0.2f), new Color(0.55f, 0.55f, 0.58f));

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;   // bursts come from Emit()

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.4f;

        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;
        Gradient alpha = new Gradient();
        alpha.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = alpha;

        PrefabUtility.SaveAsPrefabAsset(root, DebrisPath);
        Object.DestroyImmediate(root);
        Debug.Log("CrashChaosBuilder: created " + DebrisPath);
        return true;
    }

    // The chips fade through the particles' colour alpha, which only shows on a transparent material.
    // Only the surface fields are set, and only while the material is still opaque, so other edits stay.
    private static void MakeTransparent(Material material)
    {
        if (material.GetFloat("_Surface") >= 0.5f) return;
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
    }

    private static bool Patch(string path, System.Func<GameObject, bool> fill)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!fill(root))
            {
                Debug.LogError("CrashChaosBuilder: a link is missing for " + path + "; prefab not saved.");
                return false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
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
