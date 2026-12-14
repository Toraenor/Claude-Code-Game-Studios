using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Builds the Storybook Cel look (art bible): lighting presets for each mood, the gradient sky material, the
/// colour-grade volume profile and the Atmosphere prefab; converts the game's URP Lit materials to the toon shader
/// (colour kept); turns post-processing on for the camera prefabs. Each asset is made only when missing.
/// Batch: Unity.exe -batchmode -quit -projectPath PizzaCoop -executeMethod StorybookBuilder.BuildAll
/// </summary>
public static class StorybookBuilder
{
    public const string ToonShaderName = "PizzaRush/StorybookToon";
    private const string PresetFolder = "Assets/Data/Atmosphere";
    private const string PrefabPath = "Assets/Prefabs/Atmosphere.prefab";
    private const string SkyMaterialPath = "Assets/Materials/StorybookSky.mat";
    private const string ProfilePath = "Assets/Settings/StorybookGrade.asset";

    [MenuItem("PizzaRush/Build Storybook Look")]
    public static void BuildAll()
    {
        AssetDatabase.Refresh();
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data");
        DrivingTestSceneBuilder.EnsureFolder(PresetFolder);
        ConfigureShadows();
        BuildPresets();
        BuildSkyMaterial();
        BuildProfile();
        BuildPrefab();
        int converted = ConvertMaterials();
        ApplyTruckPalette();
        ApplyWorldPalette();
        EnablePostProcessing("Assets/Prefabs/DriverCamera.prefab");
        EnablePostProcessing("Assets/Prefabs/CookCamera.prefab");
        AssetDatabase.SaveAssets();
        Debug.Log("StorybookBuilder: done, " + converted + " materials moved to " + ToonShaderName);
    }

    /// <summary>Soft main-light shadows and 2 cascades on the project's URP asset: the cast shadow is half the Storybook look.</summary>
    private static void ConfigureShadows()
    {
        UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PizzaRushURP.asset");
        if (asset == null) { Debug.LogWarning("StorybookBuilder: URP asset not found; shadows not configured."); return; }
        SerializedObject so = new SerializedObject(asset);
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.FindProperty("m_ShadowCascadeCount").intValue = 2;
        so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
        so.FindProperty("m_ShadowDistance").floatValue = 60f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
    }

    // ---- Moods (art bible section 2) ----
    private static void BuildPresets()
    {
        Preset("FreeDriving", p => { });
        Preset("HazardDense", p =>
        {
            p.sunAngles = new Vector2(40f, -30f); p.sunColor = new Color(1f, 0.94f, 0.82f); p.sunIntensity = 0.95f;
            p.skyHorizon = new Color(1f, 0.74f, 0.55f); p.fogColor = new Color(1f, 0.78f, 0.6f); p.fogDensity = 0.004f;
        });
        Preset("Kitchen", p =>
        {
            p.sunColor = new Color(1f, 0.86f, 0.66f); p.ambientEquator = new Color(0.95f, 0.72f, 0.58f);
        });
        Preset("Delivery", p =>
        {
            p.sunAngles = new Vector2(12f, -35f); p.sunColor = new Color(1f, 0.78f, 0.52f); p.sunIntensity = 0.9f;
            p.skyHorizon = new Color(1f, 0.62f, 0.5f); p.skyMid = new Color(0.95f, 0.72f, 0.72f); p.skyZenith = new Color(0.62f, 0.55f, 0.82f);
            p.sunGlow = new Color(1f, 0.7f, 0.35f); p.fogColor = new Color(1f, 0.7f, 0.62f);
        });
        Preset("Pressure", p =>
        {
            p.sunAngles = new Vector2(10f, -30f); p.sunColor = new Color(0.9f, 0.85f, 0.95f); p.sunIntensity = 0.75f;
            p.skyHorizon = new Color(0.78f, 0.6f, 0.78f); p.skyMid = new Color(0.55f, 0.52f, 0.8f); p.skyZenith = new Color(0.32f, 0.3f, 0.62f);
            p.fogColor = new Color(0.58f, 0.5f, 0.76f); p.fogDensity = 0.008f;
            p.ambientSky = new Color(0.45f, 0.45f, 0.72f);
        });
        Preset("Menu", p =>
        {
            p.sunAngles = new Vector2(8f, -50f); p.sunColor = new Color(1f, 0.82f, 0.62f);
            p.skyHorizon = new Color(1f, 0.78f, 0.68f); p.skyZenith = new Color(0.78f, 0.8f, 0.94f); p.fogDensity = 0.003f;
        });
    }

    private static void Preset(string name, System.Action<AtmospherePreset> shape)
    {
        string path = PresetFolder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<AtmospherePreset>(path) != null) return;
        AtmospherePreset preset = ScriptableObject.CreateInstance<AtmospherePreset>();
        shape(preset);
        AssetDatabase.CreateAsset(preset, path);
    }

    private static void BuildSkyMaterial()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath) != null) return;
        Shader sky = Shader.Find("PizzaRush/StorybookSky");
        if (sky == null) { Debug.LogError("StorybookBuilder: shader PizzaRush/StorybookSky not found."); return; }
        AssetDatabase.CreateAsset(new Material(sky), SkyMaterialPath);
    }

    private static void BuildProfile()
    {
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null) return;
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.0f); bloom.intensity.Override(0.28f); bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.9f, 0.75f));
        ColorAdjustments grade = profile.Add<ColorAdjustments>(true);
        grade.saturation.Override(14f); grade.contrast.Override(8f); grade.postExposure.Override(0.1f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.2f); vignette.smoothness.Override(0.6f);
        vignette.color.Override(new Color(0.22f, 0.15f, 0.32f));
        ShadowsMidtonesHighlights smh = profile.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.9f, 0.88f, 1.05f, 0f));
        smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.92f, 0f));
        EditorUtility.SetDirty(profile);
    }

    private static void BuildPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        GameObject root = new GameObject("Atmosphere");
        GameObject sunObject = new GameObject("Sun");
        sunObject.transform.SetParent(root.transform, false);
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        GameObject volumeObject = new GameObject("Grade");
        volumeObject.transform.SetParent(root.transform, false);
        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);

        Atmosphere atmosphere = root.AddComponent<Atmosphere>();
        DrivingTestSceneBuilder.SetReference(atmosphere, "_preset", AssetDatabase.LoadAssetAtPath<AtmospherePreset>(PresetFolder + "/FreeDriving.asset"));
        DrivingTestSceneBuilder.SetReference(atmosphere, "_sun", sun);
        DrivingTestSceneBuilder.SetReference(atmosphere, "_skyMaterial", AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath));
        if (volume.sharedProfile == null) { Debug.LogError("StorybookBuilder: grade profile missing; Atmosphere prefab not saved."); Object.DestroyImmediate(root); return; }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    // ---- Materials ----
    private static int ConvertMaterials()
    {
        Shader toon = Shader.Find(ToonShaderName);
        if (toon == null) { Debug.LogError("StorybookBuilder: toon shader not found (compile error?)."); return 0; }
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) continue;
            if (m.shader.name == UrpSetup.LitShaderName)
            {
                if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue; // transparent stays on Lit
                Color color = m.GetColor("_BaseColor");
                Color emission = m.IsKeywordEnabled("_EMISSION") ? m.GetColor("_EmissionColor") : Color.black;
                m.shader = toon;
                m.SetColor("_BaseColor", color);
                m.SetColor("_EmissionColor", emission);
                count++;
            }
            if (m.shader != toon) continue;
            m.SetFloat("_OutlineWidth", OutlineWidthFor(Path.GetFileNameWithoutExtension(path)));
            m.SetFloat("_GrainStrength", Path.GetFileNameWithoutExtension(path).StartsWith("pizza_truck") ? 0.035f : 0.07f);
            EditorUtility.SetDirty(m);
        }
        return count;
    }

    /// <summary>Outline tiers from art bible section 3: ground none, environment thin, gameplay props 3 px, hero 4 px.</summary>
    internal static float OutlineWidthFor(string materialName)
    {
        string n = materialName.ToLowerInvariant();
        foreach (string ground in new[] { "asphalt", "grass", "sidewalk", "park", "canal", "road", "path", "gravel", "ground", "markings", "line", "boundary", "wall" })
            if (n.Contains(ground)) return 0f;
        if (n.StartsWith("building") || n.Contains("bark") || n.Contains("bush") || n.Contains("arch")) return 1.5f;
        if (n.StartsWith("truck") || n.StartsWith("cook") || n.StartsWith("cab") || n.StartsWith("customer")) return 4f;
        return 3f;
    }

    // Truck colours from art bible section 4 (the model's own Blender colours are only previews). Re-applied on every build.
    private static readonly (string material, string hex, string emissionHex)[] TruckPalette =
    {
        ("TruckRed", "D8402E", null), ("TruckCream", "F6E8C8", null), ("TruckInterior", "B8895A", null), ("TruckDark", "1E1A2B", null),
        ("TruckGlass", "8FC4E8", null), ("TruckHeadlight", "FFD86B", "3A2E10"), ("TruckTaillight", "FF5A3C", "5A1A0C"),
        ("TruckTyre", "2A2438", null), ("TruckHub", "F6E8C8", null), ("TruckChrome", "D9D2C3", null),
        ("PizzaCrust", "D9913A", null), ("PizzaCheese", "FFD23F", null), ("PizzaPepperoni", "C23424", null),
    };

    /// <summary>City mood (2026-12-14): the road reads plum-slate against the warm sun and the ground stays Meadow Sage. Re-applied every run.</summary>
    private static void ApplyWorldPalette()
    {
        foreach ((string name, Color color) in new (string, Color)[] {
            ("Asphalt", new Color(0.30f, 0.28f, 0.40f)),
            ("Sidewalk", new Color(0.80f, 0.74f, 0.66f)),
            ("Grass", new Color(0.50f, 0.62f, 0.32f)) })
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + name + ".mat");
            if (m == null) { Debug.LogWarning("StorybookBuilder: world material " + name + " missing."); continue; }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
        }
    }

    private static void ApplyTruckPalette()
    {
        foreach ((string name, string hex, string emissionHex) in TruckPalette)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/pizza_truck_" + name + ".mat");
            if (m == null || m.shader.name != ToonShaderName) { Debug.LogWarning("StorybookBuilder: truck material " + name + " missing or not on the toon shader."); continue; }
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            m.SetColor("_BaseColor", color);
            if (emissionHex != null) { ColorUtility.TryParseHtmlString("#" + emissionHex, out Color e); m.SetColor("_EmissionColor", e); }
            EditorUtility.SetDirty(m);
        }
    }

    private static void EnablePostProcessing(string path)
    {
        if (!File.Exists(path)) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
        {
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.Skybox;
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
