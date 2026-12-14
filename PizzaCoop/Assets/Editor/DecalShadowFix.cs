using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Flat things that lie on the road (oil slicks, potholes, storm drains) must not cast shadows: a shadow map cannot resolve a
/// few centimetres of height, so they threw a ghost "double" of themselves onto the asphalt. Sets every renderer of those prefabs to
/// not cast shadows (they still receive them). Idempotent. Menu PizzaRush/Fix Decal Shadows; batch DecalShadowFix.Run.
/// </summary>
public static class DecalShadowFix
{
    private static readonly string[] Prefix = { "OilSlick", "Pothole", "StormDrain" };

    [MenuItem("PizzaRush/Fix Decal Shadows")]
    public static void Run()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            bool match = false;
            foreach (string p in Prefix) if (name.StartsWith(p)) match = true;
            if (!match) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; dirty = true; }
            if (dirty) { PrefabUtility.SaveAsPrefabAsset(root, path); changed++; }
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("DecalShadowFix: " + changed + " prefabs updated");
    }
}
