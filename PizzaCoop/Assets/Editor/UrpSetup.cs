using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Puts the project on the Universal Render Pipeline (project.yaml: rendering URP; the Built-in
/// pipeline is deprecated since Unity 6.5). Creates the pipeline and renderer assets when missing,
/// assigns them in Graphics and every Quality level, and converts the game's Built-in "Standard"
/// materials in Assets/Materials to URP Lit, keeping their colour and smoothness. Safe to run again.
/// Batch: Unity.exe -batchmode -quit -projectPath PizzaCoop -executeMethod UrpSetup.SetUp
/// </summary>
public static class UrpSetup
{
    private const string SettingsFolder = "Assets/Settings";
    private const string PipelinePath = SettingsFolder + "/PizzaRushURP.asset";
    private const string RendererPath = SettingsFolder + "/PizzaRushURP_Renderer.asset";
    private const string DefaultPostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

    /// <summary>The shader the game's materials use under URP.</summary>
    public const string LitShaderName = "Universal Render Pipeline/Lit";

    /// <summary>Creates and assigns the URP asset, then converts the Built-in materials.</summary>
    [MenuItem("PizzaRush/Set Up URP")]
    public static void SetUp()
    {
        DrivingTestSceneBuilder.EnsureFolder(SettingsFolder);

        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            UniversalRendererData renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
            AssetDatabase.CreateAsset(renderer, RendererPath);
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(current, false);

        Shader lit = Shader.Find(LitShaderName);
        if (lit == null)
        {
            Debug.LogError("UrpSetup: shader '" + LitShaderName + "' not found. Is com.unity.render-pipelines.universal installed?");
            return;
        }

        int converted = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { DrivingTestSceneBuilder.MaterialFolder }))
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (material.shader.name != "Standard") continue;
            Color color = material.GetColor("_Color");
            float smoothness = material.GetFloat("_Glossiness");
            float metallic = material.GetFloat("_Metallic");
            material.shader = lit;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            converted++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("UrpSetup: pipeline " + PipelinePath + " assigned to Graphics and " + QualitySettings.names.Length + " quality levels; " + converted + " materials converted to URP Lit.");
    }
}
