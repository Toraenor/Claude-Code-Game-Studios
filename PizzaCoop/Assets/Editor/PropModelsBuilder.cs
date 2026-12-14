using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up story 011: the Blender models of the props (Assets/Models/*.fbx) as prefabs.
/// Extracts the models' materials to Assets/Materials once per name (Prop_*.mat, URP Lit; the lamp lens, car lights, office beacon and
/// pizzeria sign emissive), creates the variant prefabs in Assets/Prefabs (Tree_A.., Bush_A.., Hydrant_A.., StreetLamp_B/C, HayBale_A.., Cone_A..,
/// Pothole_A.., OilSlick_A.., SpeedBump_A.., Sedan_A.., Van_A.., Tractor_A.., StormDrain_A.., Building_A..F), each a Model child holding the FBX
/// and carrying the gameplay component and links of the primitive prefab of its kind, creates the BuildingModules_A..F.asset module sizes,
/// and fills the City prefab's new lists. Menu: PizzaRush/Set Up Prop Models. Command line: -executeMethod PropModelsBuilder.Apply.
/// Every step patches only what is missing, so it is safe to run again and keeps the editor's edits.
/// The old primitive prefabs stay: they are the fallback of each list and the boundary wall (BuildingBrick).
/// Models are visual only: hit sizes, shapes and tuning of the hazards, cars and props are unchanged.
/// </summary>
public static class PropModelsBuilder
{
    private const string ModelFolder = "Assets/Models/";
    private const string PrefabFolder = "Assets/Prefabs/";
    private const string DataFolder = "Assets/Data/";
    private const string CityPath = "Assets/Prefabs/City.prefab";
    private const string PropMaterialPrefix = "Prop_";

    // The Blender models face -Z in Unity (the exporter's axes): the Model child turns them 180 degrees about Y so the front is +Z
    private static readonly Quaternion ModelTurn = Quaternion.Euler(0f, 180f, 0f);

    // The speed bump model is 10.8 x 0.9 m with the hump along x; the hazard stretches its Body child to the road width and the bump length
    private const float BumpModelWidth = 10.8f, BumpModelDepth = 0.9f;

    private static readonly string[] Letters = { "A", "B", "C" };
    private static readonly string[] EmissiveMaterials = { "LampLight", "CarHeadlight", "CarTaillight", "OfficeBeacon", "PizzeriaOpenSign" };

    private enum Kind { Plain, Cone, SpeedBump, Pothole, Oil, Sedan, Van, Tractor, Building, Ramp }

    // fbx name (without extension), prefab name, kind
    private static List<(string fbx, string prefab, Kind kind)> Table()
    {
        List<(string, string, Kind)> t = new List<(string, string, Kind)>();
        foreach (string l in Letters)
        {
            string lower = l.ToLowerInvariant();
            t.Add(("tree_" + lower, "Tree_" + l, Kind.Plain));
            t.Add(("bush_" + lower, "Bush_" + l, Kind.Plain));
            t.Add(("hydrant_" + lower, "Hydrant_" + l, Kind.Plain));
            t.Add(("hay_bale_" + lower, "HayBale_" + l, Kind.Plain));
            t.Add(("storm_drain_" + lower, "StormDrain_" + l, Kind.Plain));
            t.Add(("cone_" + lower, "Cone_" + l, Kind.Cone));
            t.Add(("pothole_" + lower, "Pothole_" + l, Kind.Pothole));
            t.Add(("oil_slick_" + lower, "OilSlick_" + l, Kind.Oil));
            t.Add(("speed_bump_" + lower, "SpeedBump_" + l, Kind.SpeedBump));
            t.Add(("ramp_" + lower, "Ramp_" + l, Kind.Ramp));   // optional: skipped with a log while the FBX is not there
            t.Add(("sedan_" + lower, "Sedan_" + l, Kind.Sedan));
            t.Add(("van_" + lower, "Van_" + l, Kind.Van));
            t.Add(("tractor_" + lower, "Tractor_" + l, Kind.Tractor));
            if (l != "A") t.Add(("street_lamp_" + lower, "StreetLamp_" + l, Kind.Plain));   // the lamp's variant A is the existing StreetLamp prefab
        }
        foreach (string l in new[] { "A", "B", "C", "D", "E", "F" })
            t.Add(("building_" + l.ToLowerInvariant(), "Building_" + l, Kind.Building));
        return t;
    }

    /// <summary>Applies every step. Returns false when one could not be done.</summary>
    [MenuItem("PizzaRush/Set Up Prop Models")]
    public static bool Apply()
    {
        DrivingTestSceneBuilder.EnsureFolder(DataFolder.TrimEnd('/'));
        DrivingTestSceneBuilder.EnsureFolder(DrivingTestSceneBuilder.MaterialFolder);
        AssetDatabase.Refresh();
        var table = Table();

        bool ok = true;
        // Ramps are optional until the artists deliver ramp_a..c.fbx
        foreach (var entry in table.Where(e => e.kind == Kind.Ramp && !File.Exists(ModelFolder + e.fbx + ".fbx")))
            Debug.Log("PropModelsBuilder: " + ModelFolder + entry.fbx + ".fbx is not there yet; " + entry.prefab + " skipped.");
        table = table.Where(e => e.kind != Kind.Ramp || File.Exists(ModelFolder + e.fbx + ".fbx")).ToList();
        foreach (var entry in table)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + entry.fbx + ".fbx") == null)
            {
                Debug.LogError("PropModelsBuilder: " + ModelFolder + entry.fbx + ".fbx is missing or did not import.");
                ok = false;
            }
        if (!ok) return false;

        foreach (var entry in table) ok &= ExtractMaterials(ModelFolder + entry.fbx + ".fbx");
        ok &= ExtractMaterials(ModelFolder + "street_lamp.fbx") && FixMaterials();
        AssetDatabase.SaveAssets();
        if (!ok) return false;

        foreach (var entry in table)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + entry.prefab + ".prefab") == null)
                ok &= CreatePrefab(entry.fbx, entry.prefab, entry.kind);
        AssetDatabase.SaveAssets();
        foreach (string kind in new[] { "Sedan", "Van", "Tractor" })
            foreach (string l in Letters) ok &= RefreshTinted(kind + "_" + l);
        ok = ok && PatchCity() && PatchRoute();
        AssetDatabase.SaveAssets();
        Debug.Log("PropModelsBuilder: " + (ok ? "done" : "FAILED"));
        return ok;
    }

    // ---- Materials ----

    // Moves each embedded material to Assets/Materials/Prop_<name>.mat the first time its name is met; later models with that name are remapped to it.
    // When the FBX file changed since the last run (its MD5 is kept in the importer's userData), its remaps are lifted for one import and the
    // colours it now carries are copied into the Prop_* assets, so a recoloured model recolours its materials.
    internal static bool ExtractMaterials(string modelPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("PropModelsBuilder: no model importer for " + modelPath);
            return false;
        }
        string hash = FileHash(modelPath);
        bool refresh = importer.userData != hash;
        if (refresh)
        {
            var mapped = importer.GetExternalObjectMap().Where(e => e.Key.type == typeof(Material)).Select(e => e.Key).ToArray();
            if (mapped.Length > 0)
            {
                foreach (var id in mapped) importer.RemoveRemap(id);
                importer.SaveAndReimport();
            }
        }
        var map = importer.GetExternalObjectMap();
        bool changed = refresh;
        foreach (Material material in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().ToArray())
        {
            var id = new AssetImporter.SourceAssetIdentifier(material);
            if (map.ContainsKey(id)) continue;
            string target = DrivingTestSceneBuilder.MaterialFolder + "/" + PropMaterialPrefix + material.name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(target);
            if (existing == null)
            {
                string error = AssetDatabase.ExtractAsset(material, target);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogError("PropModelsBuilder: could not extract " + material.name + " from " + modelPath + ": " + error);
                    return false;
                }
            }
            else
            {
                if (refresh) CopyLook(material, existing);
                else if (material.HasProperty("_BaseColor") && existing.HasProperty("_BaseColor") && !Close(material.GetColor("_BaseColor"), existing.GetColor("_BaseColor")))
                    Debug.LogWarning("PropModelsBuilder: material '" + material.name + "' in " + modelPath + " has another colour than the shared " + target + "; the shared one is used.");
                importer.AddRemap(id, existing);
            }
            changed = true;
        }
        if (changed)
        {
            importer.userData = hash;
            importer.SaveAndReimport();
            Debug.Log("PropModelsBuilder: materials of " + modelPath + " extracted, remapped or refreshed");
        }
        return true;
    }

    private static string FileHash(string assetPath)
    {
        using (var md5 = System.Security.Cryptography.MD5.Create())
        using (var stream = File.OpenRead(assetPath))
            return System.BitConverter.ToString(md5.ComputeHash(stream)).Replace("-", "");
    }

    // The colour, emission, smoothness and metallic of an imported material onto a Prop_* asset
    private static void CopyLook(Material from, Material to)
    {
        foreach (string color in new[] { "_BaseColor", "_Color", "_EmissionColor" })
            if (from.HasProperty(color) && to.HasProperty(color) && from.GetColor(color) != to.GetColor(color))
            {
                to.SetColor(color, from.GetColor(color));
                EditorUtility.SetDirty(to);
            }
        foreach (string value in new[] { "_Smoothness", "_Metallic" })
            if (from.HasProperty(value) && to.HasProperty(value) && !Mathf.Approximately(from.GetFloat(value), to.GetFloat(value)))
            {
                to.SetFloat(value, from.GetFloat(value));
                EditorUtility.SetDirty(to);
            }
        if (from.IsKeywordEnabled("_EMISSION") && !to.IsKeywordEnabled("_EMISSION"))
        {
            to.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(to);
        }
    }

    private static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.05f;

    // Every Prop_* material is URP Lit; the lights are emissive
    internal static bool FixMaterials()
    {
        Shader lit = Shader.Find(UrpSetup.LitShaderName);
        if (lit == null)
        {
            Debug.LogError("PropModelsBuilder: shader '" + UrpSetup.LitShaderName + "' not found.");
            return false;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Material " + PropMaterialPrefix, new[] { DrivingTestSceneBuilder.MaterialFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileName(path).StartsWith(PropMaterialPrefix)) continue;
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool dirty = false;
            if (m.shader != lit)
            {
                Color color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                float smoothness = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.4f;
                m.shader = lit;
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                dirty = true;
            }
            string name = Path.GetFileNameWithoutExtension(path).Substring(PropMaterialPrefix.Length);
            if (EmissiveMaterials.Contains(name))
            {
                Color emission = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                if (emission.maxColorComponent < 0.1f)
                {
                    m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * 2f);
                    dirty = true;
                }
                if (!m.IsKeywordEnabled("_EMISSION"))
                {
                    m.EnableKeyword("_EMISSION");
                    dirty = true;
                }
            }
            if (dirty) EditorUtility.SetDirty(m);
        }
        return true;
    }

    // ---- Prefabs ----

    private static bool CreatePrefab(string fbxName, string prefabName, Kind kind)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + fbxName + ".fbx");
        string path = PrefabFolder + prefabName + ".prefab";
        GameObject root = new GameObject(prefabName);
        try
        {
            switch (kind)
            {
                case Kind.Cone:
                {
                    Transform visual = new GameObject("Visual").transform;
                    visual.SetParent(root.transform, false);
                    AddModel(visual, model);
                    DrivingTestSceneBuilder.SetReference(root.AddComponent<Cone>(), "_visual", visual);
                    break;
                }
                case Kind.SpeedBump:
                {
                    // The hazard sets Body's x and z scale to the road width and bump length in metres; the model inside is scaled to 1 m units
                    Transform body = new GameObject("Body").transform;
                    body.SetParent(root.transform, false);
                    body.localScale = new Vector3(BumpModelWidth, 1f, BumpModelDepth);
                    Transform holder = AddModel(body, model);
                    holder.localScale = new Vector3(1f / BumpModelWidth, 1f, 1f / BumpModelDepth);
                    DrivingTestSceneBuilder.SetReference(root.AddComponent<SpeedBump>(), "_body", body);
                    break;
                }
                case Kind.Ramp:
                {
                    // Body is stretched by Ramp.OnPlaced to (road width, ramp height, ramp length) in metres, so the model inside is normalised to a unit box
                    // standing on the ground with its low end at z = 0 and rising towards +z (the front of the model), like the plain wedge
                    Transform body = new GameObject("Body").transform;
                    body.SetParent(root.transform, false);
                    Transform holder = AddModel(body, model);
                    Renderer[] parts = holder.GetComponentsInChildren<Renderer>(true);
                    if (parts.Length == 0)
                    {
                        Debug.LogError("PropModelsBuilder: " + prefabName + " has no renderers; prefab not created.");
                        return false;
                    }
                    Bounds b = parts[0].bounds;
                    foreach (Renderer r in parts) b.Encapsulate(r.bounds);
                    Vector3 size = new Vector3(Mathf.Max(0.01f, b.size.x), Mathf.Max(0.01f, b.size.y), Mathf.Max(0.01f, b.size.z));
                    body.localScale = size;
                    holder.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
                    holder.localPosition = new Vector3(-b.center.x / size.x, -b.min.y / size.y, -b.min.z / size.z);
                    DrivingTestSceneBuilder.SetReference(root.AddComponent<Ramp>(), "_body", body);
                    break;
                }
                case Kind.Pothole:
                    AddModel(root.transform, model);
                    root.AddComponent<Pothole>();
                    break;
                case Kind.Oil:
                    AddModel(root.transform, model);
                    root.AddComponent<OilSlick>();
                    break;
                case Kind.Sedan:
                case Kind.Van:
                case Kind.Tractor:
                {
                    AddModel(root.transform, model);
                    Renderer[] paint = root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Paint_")).ToArray();
                    if (paint.Length == 0 || paint.Any(r => r.sharedMaterials.Length != 1))
                    {
                        Debug.LogError("PropModelsBuilder: " + prefabName + " needs Paint_* renderers with one material each; prefab not created.");
                        return false;
                    }
                    TrafficCar car = root.AddComponent<TrafficCar>();
                    SerializedObject so = new SerializedObject(car);
                    so.FindProperty("_kind").enumValueIndex = (int)(kind == Kind.Sedan ? CarKind.Sedan : kind == Kind.Van ? CarKind.Van : CarKind.Tractor);
                    SerializedProperty list = so.FindProperty("_tinted");
                    list.arraySize = paint.Length;
                    for (int i = 0; i < paint.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = paint[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                    break;
                }
                case Kind.Building:
                    if (!BuildBuilding(root, model, prefabName)) return false;
                    break;
                default:
                    AddModel(root.transform, model);
                    break;
            }
            Report(root, prefabName);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("PropModelsBuilder: created " + path);
            return true;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // A Model child turned to face +Z, holding the FBX
    private static Transform AddModel(Transform parent, GameObject fbx)
    {
        Transform holder = new GameObject("Model").transform;
        holder.SetParent(parent, false);
        holder.localRotation = ModelTurn;
        PrefabUtility.InstantiatePrefab(fbx, holder);
        return holder;
    }

    // A building module is ONE renderer (a mesh with a submesh per material, saved in Assets/Models/Combined): its 70 to 110 parts would be
    // far too many renderers in the city (each building stacks several copies of a module). The prefab holds the combined modules, not the FBX.
    private static bool BuildBuilding(GameObject root, GameObject model, string prefabName)
    {
        string fbxName = prefabName.Replace("Building_", "building_").ToLowerInvariant();
        Transform holder = new GameObject("Model").transform;
        holder.SetParent(root.transform, false);
        holder.localRotation = ModelTurn;
        DrivingTestSceneBuilder.EnsureFolder("Assets/Models/Combined");
        Transform[] built = new Transform[3];
        string[] names = { "GroundFloor", "Floor", "Roof" };
        for (int i = 0; i < 3; i++)
        {
            Transform source = FindDeep(model.transform, names[i]);
            if (source == null)
            {
                Debug.LogError("PropModelsBuilder: " + prefabName + " has no " + names[i] + " module; prefab not created.");
                return false;
            }
            GameObject module = new GameObject(names[i]);
            module.transform.SetParent(holder, false);
            Combine(source, module, "Assets/Models/Combined/" + fbxName + "_" + names[i] + ".asset");
            built[i] = module.transform;
        }
        Transform ground = built[0], floor = built[1], roof = built[2];

        string letter = prefabName.Substring(prefabName.Length - 1);
        string assetPath = DataFolder + "BuildingModules_" + letter + ".asset";
        BuildingModules modules = AssetDatabase.LoadAssetAtPath<BuildingModules>(assetPath);
        if (modules == null)
        {
            modules = ScriptableObject.CreateInstance<BuildingModules>();
            // Module heights measured from the model (the three modules are all based at the ground)
            modules.groundFloorHeight = Mathf.Round(Top(ground) * 100f) / 100f;
            modules.floorHeight = Mathf.Round(Top(floor) * 100f) / 100f;
            modules.roofHeight = Mathf.Ceil(Top(roof) * 100f) / 100f;
            AssetDatabase.CreateAsset(modules, assetPath);
        }
        BuildingStack stack = root.AddComponent<BuildingStack>();
        SerializedObject so = new SerializedObject(stack);
        so.FindProperty("_modules").objectReferenceValue = modules;
        so.FindProperty("_groundFloor").objectReferenceValue = ground;
        so.FindProperty("_floor").objectReferenceValue = floor;
        so.FindProperty("_roof").objectReferenceValue = roof;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("PropModelsBuilder: " + prefabName + " modules ground " + modules.groundFloorHeight + " m, floor " + modules.floorHeight + " m, roof " + modules.roofHeight
            + " m; one renderer per module; FBX root local rotation " + model.transform.localEulerAngles + " scale " + model.transform.localScale
            + "; module base positions " + ground.localPosition + " " + floor.localPosition + " " + roof.localPosition);
        return true;
    }

    // Merges every mesh under a source module (positions relative to the module) into one mesh, one submesh per material, saved as an asset
    // (kept if it exists); puts it on the target object with the materials in submesh order
    private static void Combine(Transform source, GameObject target, string meshPath)
    {
        var order = new List<Material>();
        var groups = new Dictionary<Material, List<CombineInstance>>();
        foreach (MeshFilter mf in source.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mf.sharedMesh == null || mr.sharedMaterials.Length == 0) continue;
            Matrix4x4 toModule = source.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Material[] materials = mr.sharedMaterials;
            for (int i = 0; i < mf.sharedMesh.subMeshCount; i++)
            {
                Material m = materials[Mathf.Min(i, materials.Length - 1)];
                if (m == null) continue;
                if (!groups.TryGetValue(m, out List<CombineInstance> list))
                {
                    list = new List<CombineInstance>();
                    groups[m] = list;
                    order.Add(m);
                }
                list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = i, transform = toModule });
            }
        }
        Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (combined == null)
        {
            var perMaterial = new List<CombineInstance>();
            foreach (Material m in order)
            {
                Mesh part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                part.CombineMeshes(groups[m].ToArray(), true, true);
                perMaterial.Add(new CombineInstance { mesh = part, subMeshIndex = 0, transform = Matrix4x4.identity });
            }
            combined = new Mesh { name = Path.GetFileNameWithoutExtension(meshPath), indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            combined.CombineMeshes(perMaterial.ToArray(), false, false);
            combined.RecalculateBounds();
            foreach (CombineInstance c in perMaterial) Object.DestroyImmediate(c.mesh);
            AssetDatabase.CreateAsset(combined, meshPath);
        }
        target.AddComponent<MeshFilter>().sharedMesh = combined;
        target.AddComponent<MeshRenderer>().sharedMaterials = order.ToArray();
    }

    // Highest point of a module's renderers above the root (the scene root is at the origin)
    private static float Top(Transform module)
    {
        Renderer[] renderers = module.GetComponentsInChildren<Renderer>();
        return renderers.Length == 0 ? 0f : renderers.Max(r => r.bounds.max.y);
    }

    private static Transform FindDeep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    // Logs the size of the model and, for the parts whose side matters, where they are
    private static void Report(GameObject root, string prefabName)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("PropModelsBuilder: " + prefabName + " has no renderers.");
            return;
        }
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        string extra = "";
        Renderer kerb = renderers.FirstOrDefault(r => r.name == "KerbStrip");
        if (kerb != null) extra = "; KerbStrip centre z " + (kerb.bounds.center.z - root.transform.position.z).ToString("0.00") + " (positive = kerb side is +z)";
        foreach (Renderer r in renderers.Where(r => r.name == "Door" || r.name == "OpenSign" || r.name.EndsWith("_Tyre")))
            extra += "; " + r.name + " centre " + r.bounds.center.ToString("0.00") + " size " + r.bounds.size.ToString("0.00");
        Debug.Log("PropModelsBuilder: " + prefabName + " bounds min " + b.min.ToString("0.00") + " max " + b.max.ToString("0.00") + ", " + renderers.Length + " renderers" + extra);
    }

    // The car's _tinted list = every Paint_* renderer of its model now (the model gains parts when it is redrawn); other links are left alone
    private static bool RefreshTinted(string prefabName)
    {
        string path = PrefabFolder + prefabName + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return true;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            TrafficCar car = root.GetComponent<TrafficCar>();
            Renderer[] paint = root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Paint_")).ToArray();
            if (car == null || paint.Length == 0 || paint.Any(r => r.sharedMaterials.Length != 1))
            {
                Debug.LogError("PropModelsBuilder: " + prefabName + " has no TrafficCar or no single-material Paint_* renderers.");
                return false;
            }
            SerializedObject so = new SerializedObject(car);
            SerializedProperty list = so.FindProperty("_tinted");
            bool same = list.arraySize == paint.Length;
            for (int i = 0; same && i < paint.Length; i++) same = list.GetArrayElementAtIndex(i).objectReferenceValue == paint[i];
            string others = string.Join(",", root.GetComponentsInChildren<Renderer>(true).Where(r => !r.name.StartsWith("Paint_") && r.sharedMaterials.Any(m => m != null && m.name.Contains("Accent"))).Select(r => r.name + ":" + r.sharedMaterials[0].name).Distinct());
            if (!same)
            {
                list.arraySize = paint.Length;
                for (int i = 0; i < paint.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = paint[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            Debug.Log("PropModelsBuilder: " + prefabName + " tinted " + paint.Length + " Paint_* renderers" + (same ? " (unchanged)" : " (refreshed)") + (others.Length > 0 ? "; untinted accents " + others : ""));
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- The City prefab ----

    private static bool PatchCity()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CityPath) == null)
        {
            Debug.Log("PropModelsBuilder: no " + CityPath + " yet; its lists are filled when the city prefab is created and this runs again.");
            return true;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(CityPath);
        try
        {
            CityBuilder builder = root.GetComponent<CityBuilder>();
            SerializedObject so = new SerializedObject(builder);
            bool ok = true;

            // The boundary wall keeps the plain stretched box that used to be building 0
            SerializedProperty wall = so.FindProperty("_wallPrefab");
            // (an older City prefab still holds the pink-brick building box: it moves to the darker BoundaryWall)
            if ((wall.objectReferenceValue == null || wall.objectReferenceValue.name == "BuildingBrick") && Load("BoundaryWall") != null) wall.objectReferenceValue = Load("BoundaryWall");
            if (wall.objectReferenceValue == null) wall.objectReferenceValue = Load("BuildingBrick");

            SerializedProperty buildings = so.FindProperty("_buildingPrefabs");
            bool modelled = buildings.arraySize > 0 && buildings.GetArrayElementAtIndex(0).objectReferenceValue is GameObject first && first.GetComponent<BuildingStack>() != null;
            if (!modelled) ok &= SetList(buildings, Names("Building_", "A", "B", "C", "D", "E", "F"));

            ok &= FillList(so, "_treeVariants", Names("Tree_", Letters));
            ok &= FillList(so, "_lampVariants", new[] { "StreetLamp", "StreetLamp_B", "StreetLamp_C" });
            ok &= FillList(so, "_hydrantVariants", Names("Hydrant_", Letters));
            ok &= FillList(so, "_stormDrainVariants", Names("StormDrain_", Letters));
            ok &= FillList(so, "_potholeVariants", Names("Pothole_", Letters), true);
            ok &= FillList(so, "_speedBumpVariants", Names("SpeedBump_", Letters), true);
            ok &= FillList(so, "_coneVariants", Names("Cone_", Letters), true);
            ok &= FillList(so, "_bushVariants", Names("Bush_", Letters));
            ok &= FillList(so, "_hayBaleVariants", Names("HayBale_", Letters));
            FillRamps(so);
            ok &= FillList(so, "_oilVariants", Names("OilSlick_", Letters), true);
            ok &= FillList(so, "_sedanVariants", Names("Sedan_", Letters), true);
            ok &= FillList(so, "_vanVariants", Names("Van_", Letters), true);
            ok &= FillList(so, "_tractorVariants", Names("Tractor_", Letters), true);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!ok || wall.objectReferenceValue == null)
            {
                Debug.LogError("PropModelsBuilder: a prefab for the City lists is missing; " + CityPath + " not saved.");
                return false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, CityPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The Route prefab (RouteTest): the same variant lists as the city, and its decor list of every tree, bush and hay bale look
    private static bool PatchRoute()
    {
        const string path = PrefabFolder + "Route.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return true;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            RouteBuilder builder = root.GetComponent<RouteBuilder>();
            SerializedObject so = new SerializedObject(builder);
            bool ok = true;
            SerializedProperty decor = so.FindProperty("_decorPrefabs");
            bool flat = decor.arraySize > 0 && decor.GetArrayElementAtIndex(0).objectReferenceValue is GameObject first && first.name.EndsWith("_A");
            if (!flat) ok &= SetList(decor, Names("Tree_", Letters).Concat(Names("Bush_", Letters)).Concat(Names("HayBale_", Letters)).ToArray());
            ok &= FillList(so, "_potholeVariants", Names("Pothole_", Letters), true);
            ok &= FillList(so, "_speedBumpVariants", Names("SpeedBump_", Letters), true);
            ok &= FillList(so, "_coneVariants", Names("Cone_", Letters), true);
            ok &= FillList(so, "_oilVariants", Names("OilSlick_", Letters), true);
            ok &= FillList(so, "_sedanVariants", Names("Sedan_", Letters), true);
            ok &= FillList(so, "_vanVariants", Names("Van_", Letters), true);
            ok &= FillList(so, "_tractorVariants", Names("Tractor_", Letters), true);
            FillRamps(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!ok)
            {
                Debug.LogError("PropModelsBuilder: a prefab for the Route lists is missing; " + path + " not saved.");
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

    // The ramp variants only once all three modelled ramps have been made
    private static void FillRamps(SerializedObject so)
    {
        string[] names = Names("Ramp_", Letters);
        if (names.All(n => Load(n) != null)) FillList(so, "_rampVariants", names, true);
    }

    private static string[] Names(string prefix, params string[] letters) => letters.Select(l => prefix + l).ToArray();

    private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");

    // Fills a list only when it is empty; componentLists hold the component on the prefab root (Pothole, TrafficCar, ...) instead of the GameObject
    private static bool FillList(SerializedObject so, string property, string[] prefabNames, bool components = false)
    {
        SerializedProperty list = so.FindProperty(property);
        if (list == null)
        {
            Debug.LogError("PropModelsBuilder: CityBuilder has no field " + property);
            return false;
        }
        // Filled when empty, or when an element is dead (a prefab that was deleted and made again)
        bool complete = list.arraySize > 0;
        for (int i = 0; complete && i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == null) complete = false;
        if (complete) return true;
        return SetList(list, prefabNames, components);
    }

    private static bool SetList(SerializedProperty list, string[] prefabNames, bool components = false)
    {
        Object[] values = prefabNames.Select(n =>
        {
            GameObject prefab = Load(n);
            if (prefab == null) return null;
            if (!components) return (Object)prefab;
            return (Object)(prefab.GetComponent<Hazard>() != null ? (Component)prefab.GetComponent<Hazard>() : prefab.GetComponent<TrafficCar>());
        }).ToArray();
        if (values.Any(v => v == null))
        {
            Debug.LogError("PropModelsBuilder: a prefab of " + list.propertyPath + " is missing or lacks its component: " + string.Join(", ", prefabNames));
            return false;
        }
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        return true;
    }
}

/// <summary>
/// Import fix for the story-011 models (the exporter's quirk): the children of a module empty (a building's GroundFloor, Floor and Roof, a drain's Grate)
/// come in without the empty's axis turn, so the baked parts lie on their side (turned 90 degrees about x) and the others have raw Blender positions.
/// The children are moved under a "Frame" child turned -90 degrees about x (which stands the raw positions up and cancels the baked 90 degree turn);
/// parts with no turn of their own get the matching +90 degrees. The tyre and hub of a car wheel are put back on the wheel pivot (their own turn is the axle).
/// </summary>
public class PropModelPostprocessor : AssetPostprocessor
{
    public override uint GetVersion() => 8;

    // The default axis handling (an earlier try with Bake Axis Conversion left it set in some .meta files)
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Models/") || assetPath.EndsWith("pizza_truck.fbx") || assetPath.EndsWith("street_lamp.fbx")) return;
        ((ModelImporter)assetImporter).bakeAxisConversion = false;
    }

    private static readonly string[] Modules = { "GroundFloor", "Floor", "Roof", "Grate" };

    private void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith("Assets/Models/") || assetPath.EndsWith("pizza_truck.fbx") || assetPath.EndsWith("street_lamp.fbx")) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true).ToArray())
        {
            if (t == null || t.parent == null) continue;   // a part may already be merged into its module
            if (t.parent.name.StartsWith("Wheel_"))
            {
                t.localPosition = Vector3.zero;
                continue;
            }
            if (t.parent != root.transform || t.GetComponent<MeshFilter>() != null || System.Array.IndexOf(Modules, t.name) < 0) continue;

            Transform frame = new GameObject("Frame").transform;
            frame.SetParent(t, false);
            frame.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            foreach (Transform child in t.Cast<Transform>().Where(c => c != frame).ToArray())
            {
                child.SetParent(frame, false);
                if (child.GetComponent<MeshFilter>() != null && Quaternion.Angle(child.localRotation, Quaternion.identity) < 0.5f)
                    child.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }
    }
}
