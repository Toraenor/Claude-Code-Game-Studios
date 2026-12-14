using UnityEngine;

/// <summary>
/// A modelled building (Assets/Prefabs/Building_A..F.prefab). The model has three modules, GroundFloor, Floor and Roof,
/// all based at the ground. <see cref="Build"/> stacks the ground floor, as many floors (the Floor module duplicated) as it
/// takes to reach a height, and the roof, and fits the footprint by scaling x and z only: never y, so windows and doors keep their height.
/// A footprint much wider than the model is filled with several bays side by side (<see cref="BuildingModules.maxBayStretch"/>)
/// instead of stretching one. Module sizes come from a <see cref="BuildingModules"/> asset. Story-011 (design/game-brief.md, MVP feature 4).
/// The height is rounded to a whole number of floors. Crashes use the footprint from the layout, not this model.
/// </summary>
public class BuildingStack : MonoBehaviour
{
    [Tooltip("Module sizes of this model (Assets/Data/BuildingModules_*.asset).")]
    [SerializeField] private BuildingModules _modules;
    [Tooltip("The model's GroundFloor, Floor and Roof modules (children of the model).")]
    [SerializeField] private Transform _groundFloor;
    [SerializeField] private Transform _floor;
    [SerializeField] private Transform _roof;

    private bool _built;

    /// <summary>Height of the stack after <see cref="Build"/> (m).</summary>
    public float BuiltHeight { get; private set; }

    /// <summary>Number of floor modules per bay after <see cref="Build"/>.</summary>
    public int Floors { get; private set; }

    /// <summary>Bays along the building's local x and z after <see cref="Build"/>.</summary>
    public Vector2Int Bays { get; private set; }

    private void Awake()
    {
        if (_modules == null || _groundFloor == null || _floor == null || _roof == null)
        {
            Debug.LogError("BuildingStack: the module sizes or a module is not assigned. Use a Building_* prefab (Assets/Prefabs/Building_A.prefab ...).", this);
            enabled = false;
        }
    }

    /// <summary>
    /// Puts the building on a footprint (world x, z) and stacks it to a height; the front (+z of the prefab) turns to face <paramref name="quarterTurns"/> quarter turns clockwise from +z.
    /// Call once, right after instantiating.
    /// </summary>
    public void Build(Rect footprint, float height, int quarterTurns)
    {
        if (_built || _modules == null || _groundFloor == null || _floor == null || _roof == null) return;
        _built = true;

        int turns = ((quarterTurns % 4) + 4) % 4;
        transform.SetPositionAndRotation(new Vector3(footprint.center.x, 0f, footprint.center.y), Quaternion.Euler(0f, turns * 90f, 0f));
        // A quarter turn swaps which world axis the model's x runs along
        float width = turns % 2 == 0 ? footprint.width : footprint.height;
        float depth = turns % 2 == 0 ? footprint.height : footprint.width;

        BuildingModules m = _modules;
        float maxBay = Mathf.Max(1f, m.maxBayStretch) * m.nominalFootprint;
        int baysX = Mathf.Max(1, Mathf.CeilToInt(width / maxBay - 0.001f)), baysZ = Mathf.Max(1, Mathf.CeilToInt(depth / maxBay - 0.001f));
        float bayWidth = width / baysX, bayDepth = depth / baysZ;
        Vector3 scale = new Vector3(bayWidth / m.nominalFootprint, 1f, bayDepth / m.nominalFootprint);

        Floors = Mathf.Max(0, Mathf.RoundToInt((height - m.groundFloorHeight - m.roofHeight) / m.floorHeight));
        BuiltHeight = m.groundFloorHeight + Floors * m.floorHeight + m.roofHeight;
        Bays = new Vector2Int(baysX, baysZ);

        Transform parent = _groundFloor.parent;
        Vector3 groundBase = _groundFloor.localPosition, floorBase = _floor.localPosition, roofBase = _roof.localPosition;
        for (int bx = 0; bx < baysX; bx++)
            for (int bz = 0; bz < baysZ; bz++)
            {
                Vector3 across = new Vector3(-width / 2f + (bx + 0.5f) * bayWidth, 0f, -depth / 2f + (bz + 0.5f) * bayDepth);
                bool first = bx == 0 && bz == 0;
                Module(first ? _groundFloor : null, _groundFloor, parent, groundBase + across, scale);
                for (int i = 0; i < Floors; i++)
                    Module(first && i == 0 ? _floor : null, _floor, parent, floorBase + across + Vector3.up * (m.groundFloorHeight + i * m.floorHeight), scale);
                Module(first ? _roof : null, _roof, parent, roofBase + across + Vector3.up * (m.groundFloorHeight + Floors * m.floorHeight), scale);
            }
        // With no floors the first-bay Floor template was not used: hide it
        if (Floors == 0) _floor.gameObject.SetActive(false);
    }

    // Uses the template itself when asked to (the first copy), otherwise a copy of it
    private static void Module(Transform reuse, Transform template, Transform parent, Vector3 localPosition, Vector3 scale)
    {
        Transform t = reuse != null ? reuse : Instantiate(template.gameObject, parent).transform;
        t.localPosition = localPosition;
        t.localScale = scale;
    }
}
