using UnityEngine;

/// <summary>
/// A full-width ramp. It only has to look like one: the truck follows the surface height the route
/// reports (<see cref="RouteBuilder.HeightAt"/>) and launches off the lip. Story-002.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class Ramp : Hazard
{
    private Mesh _mesh;

    /// <inheritdoc/>
    protected override void OnPlaced(RouteBuilder route)
    {
        // The wedge only depends on the tuning, so it is built once per instance
        if (_mesh != null) return;
        RouteTuning t = route.Tuning;
        float w = route.HalfWidth, l = t.rampLength, h = t.rampHeight;
        _mesh = new Mesh { name = "RampWedge" };
        _mesh.vertices = new[]
        {
            new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(-w, h, l), new Vector3(w, h, l),   // slope
            new Vector3(-w, 0f, l), new Vector3(w, 0f, l),                                                  // back
            new Vector3(-w, 0f, 0f), new Vector3(-w, h, l), new Vector3(-w, 0f, l),                          // left side
            new Vector3(w, 0f, 0f), new Vector3(w, h, l), new Vector3(w, 0f, l),                             // right side
        };
        _mesh.triangles = new[]
        {
            0, 2, 1, 1, 2, 3,      // slope
            4, 5, 2, 5, 3, 2,      // back
            6, 8, 7,               // left
            9, 10, 11,             // right
        };
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }

    /// <inheritdoc/>
    public override void Interact(RouteBuilder route, TruckController truck, float dt) { }

    private void OnDestroy()
    {
        if (_mesh != null) Destroy(_mesh);
    }
}
