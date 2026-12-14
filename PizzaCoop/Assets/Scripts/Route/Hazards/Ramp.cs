using UnityEngine;

/// <summary>
/// A full-width ramp. It only has to look like one: the truck follows the surface height the world
/// reports (<see cref="IRoadSurface.HeightAt"/>) and launches off the lip. Story-002.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class Ramp : Hazard
{
    [Tooltip("Optional modelled ramp (Ramp_A..C prefabs): a child stretched to the road width, ramp height and ramp length; the plain wedge is then not built.")]
    [SerializeField] private Transform _body;

    private Mesh _mesh;

    /// <inheritdoc/>
    protected override void OnPlaced(IDriveWorld world)
    {
        RouteTuning t = world.Tuning;
        if (_body != null)
        {
            _body.localScale = new Vector3(HalfWidth * 2f, t.rampHeight, t.rampLength);
            return;
        }
        // The wedge only depends on the tuning, so it is built once per instance
        if (_mesh != null) return;
        float w = HalfWidth, l = t.rampLength, h = t.rampHeight;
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
    public override void Interact(IDriveWorld world, TruckController truck, float dt) { }

    private void OnDestroy()
    {
        if (_mesh != null) Destroy(_mesh);
    }
}
