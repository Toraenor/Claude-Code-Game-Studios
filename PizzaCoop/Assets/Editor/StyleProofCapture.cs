using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Renders the art-direction proof to PNG without entering play mode: truck, props and a street strip in a throwaway
/// scene lit by the Atmosphere prefab. Batch: -executeMethod StyleProofCapture.Capture -proofOut C:/abs/folder
/// </summary>
public static class StyleProofCapture
{
    [MenuItem("PizzaRush/Capture Style Proof")]
    public static void Capture()
    {
        string folder = Arg("-proofOut") ?? "../production/qa/evidence/art-direction-proof";
        Directory.CreateDirectory(folder);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject atmosphere = Place("Atmosphere", Vector3.zero, 0f);
        Atmosphere atmo = atmosphere.GetComponent<Atmosphere>();
        Debug.Log("ProofDiag: atmosphere enabled=" + atmo.enabled + " before-force sunRot=" + atmosphere.GetComponentInChildren<Light>().transform.eulerAngles);
        atmo.enabled = false; atmo.enabled = true;
        UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        Light sunLight = atmosphere.GetComponentInChildren<Light>();
        Debug.Log("ProofDiag: pipeline=" + (urp != null ? urp.name : "null") + " mainShadows=" + (urp != null && urp.supportsMainLightShadows) + " shadowDistance=" + (urp != null ? urp.shadowDistance : -1f)
            + " cascades=" + (urp != null ? urp.shadowCascadeCount : -1) + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " qualityPipeline=" + QualitySettings.renderPipeline
            + " sunShadows=" + sunLight.shadows + " sunStrength=" + sunLight.shadowStrength + " sunIntensity=" + sunLight.intensity + " sunRot=" + sunLight.transform.eulerAngles + " renderSettingsSun=" + RenderSettings.sun);
        GameObject truck = Place("GameTruck", new Vector3(0f, 0f, 0f), 0f);
        // a short street: asphalt with a centre line, sidewalks, grass
        Slab("Grass", new Vector3(0f, -0.06f, 30f), new Vector3(120f, 0.1f, 160f), new Color(0.56f, 0.65f, 0.38f));
        Slab("Asphalt", new Vector3(0f, -0.02f, 30f), new Vector3(9f, 0.1f, 160f), new Color(0.36f, 0.34f, 0.42f));
        Slab("Sidewalk", new Vector3(-6f, 0f, 30f), new Vector3(3f, 0.2f, 160f), new Color(0.80f, 0.74f, 0.64f));
        Slab("Sidewalk", new Vector3(6f, 0f, 30f), new Vector3(3f, 0.2f, 160f), new Color(0.80f, 0.74f, 0.64f));
        for (int i = 0; i < 12; i++) Slab("Line", new Vector3(0f, 0.04f, i * 8f), new Vector3(0.25f, 0.02f, 3f), new Color(0.97f, 0.93f, 0.82f));
        Place("Cone_A", new Vector3(-1.5f, 0f, 14f), 20f);
        Place("Cone_B", new Vector3(-1.0f, 0f, 16f), 70f);
        Place("Cone_C", new Vector3(-0.4f, 0f, 18f), 10f);
        Place("Hydrant_A", new Vector3(5.2f, 0f, 10f), 0f);
        Place("StreetLamp", new Vector3(5.4f, 0f, 22f), 0f);
        Place("Tree_A", new Vector3(11f, 0f, 14f), 0f);
        Place("Tree_B", new Vector3(-12f, 0f, 24f), 90f);
        Place("Building_A", new Vector3(-14f, 0f, 36f), 90f);
        Place("Building_B", new Vector3(14f, 0f, 44f), -90f);
        Place("Sedan_A", new Vector3(2.0f, 0f, 38f), 180f);
        Place("HayBale_A", new Vector3(-9f, 0f, 8f), 15f);

        string tag = Arg("-tag") ?? "";
        Shot(folder, tag + "01-driver-chase", new Vector3(3.5f, 4.6f, -9f), new Vector3(0f, 1.6f, 12f));
        Shot(folder, tag + "02-truck-hero", new Vector3(5.2f, 2.2f, 6.5f), new Vector3(0f, 1.5f, 0.2f));
        Shot(folder, tag + "03-street-wide", new Vector3(-3f, 2.4f, -4f), new Vector3(2f, 2.5f, 30f));
        Shot(folder, tag + "04-truck-side-closed", new Vector3(7.5f, 2.4f, -1.2f), new Vector3(0f, 2.0f, -1.2f));
        Shot(folder, tag + "05-truck-rear", new Vector3(-3.5f, 2.6f, -9.5f), new Vector3(0f, 2.2f, -2f));
        Camera cookCamera = truck.GetComponentInChildren<Camera>();
        if (cookCamera != null) cookCamera.cullingMask = ~(1 << 6); // what SplitScreenSetup does at runtime (GameTuning.cutAwayLayer)
        if (cookCamera != null) ShotWith(folder, tag + "06-cook-cam", cookCamera);
        Object.DestroyImmediate(atmosphere);
    }

    private static GameObject Place(string prefab, Vector3 position, float yaw)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefab + ".prefab");
        if (asset == null) { Debug.LogWarning("StyleProofCapture: missing prefab " + prefab); return new GameObject(prefab + "_missing"); }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return instance;
    }

    private static void Slab(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.transform.position = position;
        cube.transform.localScale = scale;
        Material m = new Material(Shader.Find(Arg("-litGround") != null ? "Universal Render Pipeline/Lit" : StorybookBuilder.ToonShaderName));
        m.SetColor("_BaseColor", color);
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0f);
        cube.GetComponent<Renderer>().sharedMaterial = m;
    }

    /// <summary>Opens a real scene (-scene Assets/Scenes/X.unity) and renders the driver camera to -proofOut.</summary>
    public static void SceneShot()
    {
        string folder = Arg("-proofOut");
        string scenePath = Arg("-scene");
        string tag = Arg("-tag") ?? "";
        Directory.CreateDirectory(folder);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
        foreach (Atmosphere a in Object.FindObjectsByType<Atmosphere>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { a.enabled = false; a.enabled = true; }
        Camera cam = null;
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (c.name.Contains("Driver")) cam = c;
        if (cam == null) { Debug.LogError("SceneShot: no driver camera"); return; }
        GameObject truck = GameObject.Find("GameTruck");
        if (truck != null)
        {
            // edit mode has no camera follow: stand where the chase camera would
            cam.transform.position = truck.transform.position - truck.transform.forward * 11f + Vector3.up * 5.5f;
            cam.transform.LookAt(truck.transform.position + truck.transform.forward * 6f + Vector3.up * 1.5f);
            // -camRel dx,dy,dz -lookRel dx,dy,dz: a pose relative to the truck (x right, z forward), for hunting artefacts
            if (Arg("-camRel") != null)
            {
                Vector3 c = ParseVec(Arg("-camRel")), l = ParseVec(Arg("-lookRel") ?? "0,1,30");
                cam.transform.position = truck.transform.TransformPoint(c);
                cam.transform.LookAt(truck.transform.TransformPoint(l));
            }
        }
        ShotWith(folder, tag + Path.GetFileNameWithoutExtension(scenePath) + "-driver", cam);
    }

    private static Vector3 ParseVec(string text)
    {
        string[] p = text.Split(',');
        return new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static void ShotWith(string folder, string name, Camera camera)
    {
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        Render(folder, name, camera);
    }

    private static void Shot(string folder, string name, Vector3 from, Vector3 at)
    {
        GameObject cameraObject = new GameObject("ProofCamera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 55f;
        camera.allowHDR = true;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 400f;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = Arg("-noPost") == null;
        cameraObject.transform.position = from;
        cameraObject.transform.LookAt(at);

        Render(folder, name, camera);
        Object.DestroyImmediate(cameraObject);
    }

    private static void Render(string folder, string name, Camera camera)
    {
        RenderTexture target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;
        for (int i = 0; i < 2; i++) camera.Render();
        RenderTexture.active = target;
        Texture2D image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(image);
        target.Release();
        camera.targetTexture = null;
        Debug.Log("StyleProofCapture: wrote " + name);
    }

    private static string Arg(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return null;
    }
}
