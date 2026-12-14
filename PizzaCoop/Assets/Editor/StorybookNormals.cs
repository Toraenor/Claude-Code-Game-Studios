using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes averaged ("smooth") normals into the 4th UV channel of every model in Assets/Models, so the Storybook
/// outline hull stays closed on hard edges. The toon shader reads TEXCOORD3 and falls back to the normal when empty.
/// </summary>
public class StorybookNormals : AssetPostprocessor
{
    public override uint GetVersion() { return 1; }

    private void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith("Assets/Models/")) return;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>()) Bake(filter.sharedMesh);
        foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>()) Bake(skinned.sharedMesh);
    }

    internal static void Bake(Mesh mesh)
    {
        if (mesh == null) return;
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        if (vertices.Length == 0 || normals.Length != vertices.Length) return;
        Dictionary<Vector3, Vector3> sums = new Dictionary<Vector3, Vector3>(vertices.Length);
        for (int i = 0; i < vertices.Length; i++)
        {
            sums.TryGetValue(vertices[i], out Vector3 sum);
            sums[vertices[i]] = sum + normals[i];
        }
        List<Vector3> smooth = new List<Vector3>(vertices.Length);
        for (int i = 0; i < vertices.Length; i++) smooth.Add(sums[vertices[i]].normalized);
        mesh.SetUVs(3, smooth);
    }
}
