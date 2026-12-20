using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds and runs the city district of story-007 (design/game-brief.md, MVP feature 4, revised after play).
/// It is the truck's <see cref="IRoadSurface"/> (street grid, sidewalks, parks, buildings, ramps) and the
/// <see cref="IDriveWorld"/> of its hazards and traffic cars. The layout (<see cref="CityLayout"/>) is generated
/// once from <see cref="CityTuning.seed"/>; ground meshes are built from it and buildings, trees, furniture,
/// hazards and cars are instances of prefabs. Buildings, walls and props are immovable bodies in the story-006
/// impulse model. Crashes and hazards are applied inside the truck's fixed step (<see cref="TruckController.OnStepped"/>).
/// </summary>
public class CityBuilder : MonoBehaviour, IRoadSurface, IDriveWorld
{
    [SerializeField] private CityTuning _tuning;
    [Tooltip("Hazard, car and truck-box values (Assets/Data/RouteTuning.asset).")]
    [SerializeField] private RouteTuning _routeTuning;
    [Tooltip("Crash tuning (Assets/Data/CrashTuning.asset).")]
    [SerializeField] private CrashTuning _crash;
    [Tooltip("Scene link: the truck that drives in the city.")]
    [SerializeField] private TruckController _truck;

    [Header("Hazard prefabs")]
    [SerializeField] private Pothole _potholePrefab;
    [SerializeField] private SpeedBump _speedBumpPrefab;
    [SerializeField] private Cone _conePrefab;
    [SerializeField] private OilSlick _oilPrefab;
    [SerializeField] private Ramp _rampPrefab;

    [Header("Traffic prefabs")]
    [SerializeField] private TrafficCar _sedanPrefab;
    [SerializeField] private TrafficCar _vanPrefab;
    [SerializeField] private TrafficCar _tractorPrefab;

    [Header("Block pieces")]
    [Tooltip("Building looks (Building_A..F: modelled buildings with a BuildingStack, or a plain stretched box).")]
    [SerializeField] private GameObject[] _buildingPrefabs;
    [Tooltip("A plain box stretched to the district's boundary wall (never a building model).")]
    [SerializeField] private GameObject _wallPrefab;
    [SerializeField] private GameObject _treePrefab;
    [Tooltip("The kinds of street furniture, in the layout's order: lamp, then hydrant. Only the look varies (see the variant lists).")]
    [SerializeField] private GameObject[] _furniturePrefabs;

    [Header("Looks (optional lists: a prop picks one by a hash of its position and the seed, never by the layout's random stream; an empty list uses the single prefab above)")]
    [SerializeField] private GameObject[] _treeVariants;
    [SerializeField] private GameObject[] _lampVariants;
    [SerializeField] private GameObject[] _hydrantVariants;
    [Tooltip("Decorative storm drains along the street edges; empty = none.")]
    [SerializeField] private GameObject[] _stormDrainVariants;
    [SerializeField] private Pothole[] _potholeVariants;
    [SerializeField] private SpeedBump[] _speedBumpVariants;
    [SerializeField] private Cone[] _coneVariants;
    [Tooltip("Modelled ramps (Ramp_A..C); empty = the plain wedge of the Ramp prefab.")]
    [SerializeField] private Ramp[] _rampVariants;
    [Tooltip("Decoration: bushes by the buildings and along the park edges, hay bales in the parks (no crash shape); empty = none.")]
    [SerializeField] private GameObject[] _bushVariants;
    [SerializeField] private GameObject[] _hayBaleVariants;
    [SerializeField] private OilSlick[] _oilVariants;
    [SerializeField] private TrafficCar[] _sedanVariants;
    [SerializeField] private TrafficCar[] _vanVariants;
    [SerializeField] private TrafficCar[] _tractorVariants;

    // Salts keeping the variant picks of the kinds of prop apart
    private const int SaltTree = 1, SaltLamp = 2, SaltHydrant = 3, SaltPothole = 4, SaltBump = 5, SaltCone = 6, SaltOil = 7, SaltSedan = 8, SaltVan = 9, SaltTractor = 10, SaltFacing = 11, SaltRamp = 12, SaltBush = 13, SaltHay = 14, SaltNavy = 15;
    private const string NavyBuilding = "Building_F";   // the slate warehouse: the one cool block, never two side by side
    private const float ConeLineCell = 24f;

    [Header("Ground parts built from the seed")]
    [SerializeField] private MeshFilter _sidewalk;
    [SerializeField] private MeshFilter _asphalt;
    [SerializeField] private MeshFilter _park;
    [SerializeField] private MeshFilter _path;
    [SerializeField] private MeshFilter _canal;
    [SerializeField] private MeshFilter _markings;

    private class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();
    }

    private CityLayout _layout;
    private RouteRandom _random;
    private readonly List<Hazard> _hazards = new List<Hazard>();
    private readonly List<TrafficCar> _cars = new List<TrafficCar>();
    private readonly Stack<TrafficCar> _spareRivals = new Stack<TrafficCar>();
    private readonly List<Rect> _solids = new List<Rect>();
    private readonly List<Mesh> _meshes = new List<Mesh>();
    private float _speedFraction;

    /// <summary>The district layout.</summary>
    public CityLayout Layout => _layout;

    /// <summary>The city tuning.</summary>
    public CityTuning CityTuning => _tuning;

    /// <summary>The truck that drives here.</summary>
    public TruckController Truck => _truck;

    /// <summary>While true the traffic holds still (the join screen and the start countdown).</summary>
    public bool TrafficPaused { get; set; }

    /// <summary>Crashes so far (buildings, walls, props and cars).</summary>
    public int CrashCount { get; private set; }

    /// <summary>Raised when the truck crashes.</summary>
    public event System.Action OnCrashed;

    /// <inheritdoc/>
    public RouteTuning Tuning => _routeTuning;

    /// <inheritdoc/>
    public CrashTuning Crash => _crash;

    /// <inheritdoc/>
    public float SpeedFraction => _speedFraction;

    /// <inheritdoc/>
    public Vector2 TruckCenter => BodyCenter(_truck.Position, _truck.Heading);

    /// <inheritdoc/>
    public Vector2 PreviousTruckCenter => BodyCenter(_truck.PreviousPosition, _truck.Heading);

    /// <inheritdoc/>
    public float Roll() => _random.Next();

    // ---- IRoadSurface ----

    /// <inheritdoc/>
    public SurfaceKind KindAt(Vector2 position, float edgeMargin)
    {
        SurfaceKind kind = _layout.KindAt(position);
        if (kind != SurfaceKind.Asphalt || edgeMargin <= 0f) return kind;
        // Asphalt counts only this far in from its edge
        if (_layout.KindAt(position + Vector2.right * edgeMargin) != SurfaceKind.Asphalt || _layout.KindAt(position - Vector2.right * edgeMargin) != SurfaceKind.Asphalt
            || _layout.KindAt(position + Vector2.up * edgeMargin) != SurfaceKind.Asphalt || _layout.KindAt(position - Vector2.up * edgeMargin) != SurfaceKind.Asphalt)
            return SurfaceKind.Sidewalk;
        return kind;
    }

    /// <inheritdoc/>
    public float HeightAt(Vector2 position) => _layout.HeightAt(position);

    /// <inheritdoc/>
    public float OffroadSpeedScale(SurfaceKind kind) => kind == SurfaceKind.Park ? _tuning.parkSlowdown : _tuning.sidewalkSlowdown;

    /// <inheritdoc/>
    public bool TryGetGuideHeading(Vector2 position, out float heading)
    {
        heading = 0f;
        return false;
    }

    /// <inheritdoc/>
    public void NearestRoad(Vector2 position, out Vector2 point, out float heading) => _layout.NearestRoad(position, out point, out heading);

    /// <inheritdoc/>
    public void ConfineCar(ref Vector2 position, ref Vector2 velocity, Vector2 hitBox, float bounce)
    {
        Vector2 half = hitBox / 2f;
        _layout.CollectSolids(new Rect(position - half, hitBox), _solids);
        foreach (Rect solid in _solids)
        {
            if (!Overlap(position, half, solid, out Vector2 normal, out float overlap)) continue;
            position -= normal * overlap;
            float into = Vector2.Dot(velocity, normal);
            if (into > 0f) velocity -= normal * (into * (1f + bounce));
        }
    }

    /// <summary>
    /// Plays the city with these values instead of the prefab's (story 019, called by <see cref="ShiftLoader"/> before
    /// Awake). Null keeps the prefab's. The map comes from the values' seed, so the same seed draws the same map.
    /// </summary>
    public void UseShift(CityTuning tuning)
    {
        if (tuning != null) _tuning = tuning;
    }

    private void Awake()
    {
        bool missing = _tuning == null || _routeTuning == null || _crash == null || _truck == null || _potholePrefab == null || _speedBumpPrefab == null
            || _conePrefab == null || _oilPrefab == null || _rampPrefab == null || _sedanPrefab == null || _vanPrefab == null || _tractorPrefab == null
            || _buildingPrefabs == null || _buildingPrefabs.Length == 0 || HasNull(_buildingPrefabs) || _wallPrefab == null || _treePrefab == null
            || _furniturePrefabs == null || _furniturePrefabs.Length == 0 || HasNull(_furniturePrefabs)
            || _sidewalk == null || _asphalt == null || _park == null || _path == null || _canal == null || _markings == null;
        if (missing)
        {
            Debug.LogError("CityBuilder: a reference is not assigned (tuning, crash tuning, truck, a hazard, car or block prefab, or a ground part). Use the City prefab (Assets/Prefabs/City.prefab) and link the truck in the scene.", this);
            enabled = false;
            // The truck drives on this surface: without it the truck would throw every step
            if (_truck != null) _truck.enabled = false;
            return;
        }

        _random = new RouteRandom(_tuning.seed);
        _layout = new CityLayout(_tuning, _routeTuning, _buildingPrefabs.Length, _furniturePrefabs.Length, _stormDrainVariants != null ? _stormDrainVariants.Length : 0,
            (_bushVariants != null && _bushVariants.Length > 0) || (_hayBaleVariants != null && _hayBaleVariants.Length > 0));
        BuildGround();
        PlaceBlocks();
        PlaceStormDrains();
        PlaceDecor();
        PlaceHazards();
        PlaceCars();
    }

    // Unity null: a deleted prefab reference is not a C# null, so Array.IndexOf(list, null) would miss it
    private static bool HasNull(GameObject[] list)
    {
        foreach (GameObject item in list)
            if (item == null) return true;
        return false;
    }

    private void OnEnable()
    {
        if (_truck != null) _truck.OnStepped += OnTruckStepped;
    }

    private void OnDisable()
    {
        if (_truck != null) _truck.OnStepped -= OnTruckStepped;
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in _meshes) Destroy(mesh);
    }

    // ---- Building the world ----

    private void BuildGround()
    {
        CityTuning t = _tuning;
        float layer = t.layerHeight;
        MeshData sidewalk = new MeshData(), asphalt = new MeshData(), park = new MeshData(), path = new MeshData(), canal = new MeshData(), markings = new MeshData();

        // Streets running along z stop at the streets running along x, so no two asphalt rectangles overlap at a crossing
        // (overlapping coplanar triangles z-fight and show different shading there)
        for (int street = 0; street <= t.blocksX; street++)
            for (int gap = 0; gap < t.blocksZ; gap++)
                AddRect(asphalt, new Rect(street * t.Pitch, gap * t.Pitch + t.streetWidth, t.streetWidth, t.blockSize), layer);
        for (int street = 0; street <= t.blocksZ; street++)
            AddRect(asphalt, new Rect(0f, street * t.Pitch, t.SizeX, t.streetWidth), layer);

        foreach (CityBlock block in _layout.Blocks)
        {
            AddRect(sidewalk, block.Bounds, 0f);
            foreach (Rect r in block.Alleys) AddRect(asphalt, r, layer);
            foreach (Rect r in block.Parks) AddRect(park, r, layer);
            foreach (Rect r in block.Paths) AddRect(path, r, layer * 2f);
            foreach (Rect r in block.Canals) AddRect(canal, r, layer * 3f);
        }

        // Dashes on each street's centre line, none inside a crossing
        for (int street = 0; street <= t.blocksX; street++)
            AddDashes(markings, true, _layout.StreetCenter(street), layer * 3f);
        for (int street = 0; street <= t.blocksZ; street++)
            AddDashes(markings, false, _layout.StreetCenter(street), layer * 3f);

        Apply(_sidewalk, sidewalk, "Sidewalk");
        Apply(_asphalt, asphalt, "Asphalt");
        Apply(_park, park, "Park");
        Apply(_path, path, "Path");
        Apply(_canal, canal, "Canal");
        Apply(_markings, markings, "Markings");
    }

    private void AddDashes(MeshData m, bool alongZ, float centre, float y)
    {
        CityTuning t = _tuning;
        float size = alongZ ? t.SizeZ : t.SizeX;
        for (float s = 0f; s + t.dashLength < size; s += t.dashPeriod)
        {
            float mid = (s + t.dashLength / 2f) % t.Pitch;
            if (mid < t.streetWidth || mid + t.dashLength > t.Pitch + t.streetWidth - t.dashLength) continue;
            Rect dash = alongZ ? new Rect(centre - t.dashWidth / 2f, s, t.dashWidth, t.dashLength) : new Rect(s, centre - t.dashWidth / 2f, t.dashLength, t.dashWidth);
            AddRect(m, dash, y);
        }
    }

    // A flat rectangle facing up
    private static void AddRect(MeshData m, Rect r, float y)
    {
        int a = m.Vertices.Count;
        m.Vertices.Add(new Vector3(r.xMin, y, r.yMin));
        m.Vertices.Add(new Vector3(r.xMin, y, r.yMax));
        m.Vertices.Add(new Vector3(r.xMax, y, r.yMax));
        m.Vertices.Add(new Vector3(r.xMax, y, r.yMin));
        m.Triangles.AddRange(new[] { a, a + 1, a + 3, a + 3, a + 1, a + 2 });
    }

    private void Apply(MeshFilter filter, MeshData data, string meshName)
    {
        Mesh mesh = new Mesh { name = meshName, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(data.Vertices);
        mesh.SetTriangles(data.Triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        _meshes.Add(mesh);
    }

    private void PlaceBlocks()
    {
        bool[,] navy = new bool[_tuning.blocksX, _tuning.blocksZ];
        foreach (CityBlock block in _layout.Blocks)
        {
            foreach (BuildingSpec b in block.Buildings) PlaceBuilding(PickBuilding(b, block, navy), block, b);
            foreach (PropSpec tree in block.Trees) Place(CityVariants.Choose(_treeVariants, _treePrefab, _tuning.seed, tree.Position, SaltTree), tree);
            foreach (PropSpec item in block.Furniture) Place(PickFurniture(item), item);
        }
        foreach (Rect wall in _layout.Walls) PlaceBox(_wallPrefab, wall, _tuning.boundaryWallHeight);
    }

    // The layout's building look, except that the navy warehouse is used at most once per block and never in a block next to one that has it
    // (a pick by position hash among the other looks; the layout itself is unchanged)
    private GameObject PickBuilding(BuildingSpec b, CityBlock block, bool[,] navy)
    {
        GameObject prefab = _buildingPrefabs[b.Variant];
        if (prefab.name != NavyBuilding) return prefab;
        int bx = Mathf.Clamp(Mathf.FloorToInt(block.Bounds.x / _tuning.Pitch), 0, navy.GetLength(0) - 1);
        int bz = Mathf.Clamp(Mathf.FloorToInt(block.Bounds.y / _tuning.Pitch), 0, navy.GetLength(1) - 1);
        bool taken = false;
        for (int x = Mathf.Max(0, bx - 1); x <= Mathf.Min(navy.GetLength(0) - 1, bx + 1); x++)
            for (int z = Mathf.Max(0, bz - 1); z <= Mathf.Min(navy.GetLength(1) - 1, bz + 1); z++)
                taken |= navy[x, z];
        if (!taken)
        {
            navy[bx, bz] = true;
            return prefab;
        }
        var others = new List<GameObject>();
        foreach (GameObject candidate in _buildingPrefabs)
            if (candidate.name != NavyBuilding) others.Add(candidate);
        return others.Count == 0 ? prefab : others[CityVariants.Pick(_tuning.seed, b.Footprint.center, SaltNavy, others.Count)];
    }

    // Variant 0 of the layout's furniture is the lamp, 1 the hydrant (their crash sizes differ); the look is picked by position
    private GameObject PickFurniture(PropSpec item)
    {
        GameObject kind = _furniturePrefabs[item.Variant];
        return item.Variant == 0 ? CityVariants.Choose(_lampVariants, kind, _tuning.seed, item.Position, SaltLamp)
            : CityVariants.Choose(_hydrantVariants, kind, _tuning.seed, item.Position, SaltHydrant);
    }

    // A modelled building is stacked to the footprint and height and turned to face the street; a plain prefab is stretched
    private void PlaceBuilding(GameObject prefab, CityBlock block, BuildingSpec b)
    {
        if (prefab.GetComponent<BuildingStack>() == null)
        {
            PlaceBox(prefab, b.Footprint, b.Height);
            return;
        }
        GameObject instance = Instantiate(prefab, transform);
        instance.GetComponent<BuildingStack>().Build(b.Footprint, b.Height, FacingTurns(block, b.Footprint));
    }

    // Quarter turns from +z (0), clockwise: the front faces the side of the block the lot lies towards; a lot in a corner picks one of its two streets by position
    private int FacingTurns(CityBlock block, Rect footprint)
    {
        Vector2 d = footprint.center - block.Bounds.center;
        bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.y) + 0.5f;
        bool alongZ = Mathf.Abs(d.y) > Mathf.Abs(d.x) + 0.5f;
        if (!alongX && !alongZ) alongX = CityVariants.Pick(_tuning.seed, footprint.center, SaltFacing, 2) == 0;
        if (alongX) return d.x >= 0f ? 1 : 3;
        return d.y >= 0f ? 0 : 2;
    }

    // Bushes and hay bales: decoration only
    private void PlaceDecor()
    {
        foreach (PropSpec bush in _layout.Bushes)
        {
            GameObject prefab = CityVariants.Choose(_bushVariants, null, _tuning.seed, bush.Position, SaltBush);
            if (prefab != null) Place(prefab, bush);
        }
        foreach (PropSpec bale in _layout.HayBales)
        {
            GameObject prefab = CityVariants.Choose(_hayBaleVariants, null, _tuning.seed, bale.Position, SaltHay);
            if (prefab != null) Place(prefab, bale);
        }
    }

    private void PlaceStormDrains()
    {
        if (_stormDrainVariants == null || _stormDrainVariants.Length == 0) return;
        foreach (PropSpec drain in _layout.StormDrains) Place(_stormDrainVariants[drain.Variant % _stormDrainVariants.Length], drain);
    }

    private void PlaceBox(GameObject prefab, Rect footprint, float height)
    {
        GameObject box = Instantiate(prefab, transform);
        box.transform.position = new Vector3(footprint.center.x, height / 2f, footprint.center.y);
        box.transform.localScale = new Vector3(footprint.width, height, footprint.height);
    }

    private void Place(GameObject prefab, PropSpec prop)
    {
        GameObject instance = Instantiate(prefab, transform);
        instance.transform.SetPositionAndRotation(new Vector3(prop.Position.x, 0f, prop.Position.y), Quaternion.Euler(0f, prop.Yaw, 0f));
    }

    private void PlaceHazards()
    {
        foreach (HazardSpec spec in _layout.Hazards)
        {
            int seed = _tuning.seed;
            Hazard prefab = spec.Kind == HazardKind.Pothole ? CityVariants.Choose(_potholeVariants, _potholePrefab, seed, spec.Position, SaltPothole)
                : spec.Kind == HazardKind.SpeedBump ? CityVariants.Choose(_speedBumpVariants, _speedBumpPrefab, seed, spec.Position, SaltBump)
                : spec.Kind == HazardKind.Cone ? PickCone(spec)
                : spec.Kind == HazardKind.Oil ? (Hazard)CityVariants.Choose(_oilVariants, _oilPrefab, seed, spec.Position, SaltOil)
                : CityVariants.Choose(_rampVariants, _rampPrefab, seed, spec.Position, SaltRamp);
            Hazard hazard = Instantiate(prefab, transform);
            // The layout gives every hazard a random extra turn, a speed bump included; a bump is a full-width strip across the road
            // (its hit logic uses the road direction only), so it is placed square to the road. The spec itself is unchanged.
            hazard.Place(this, spec.Position, spec.Direction, spec.Kind == HazardKind.SpeedBump ? 0f : spec.Yaw, spec.HalfWidth);
            _hazards.Add(hazard);
        }
    }

    // A line of cones is one look: the cones of a line share a cell of the position hash
    private Cone PickCone(HazardSpec spec)
    {
        if (_coneVariants == null || _coneVariants.Length == 0) return _conePrefab;
        Cone pick = _coneVariants[CityVariants.PickCell(_tuning.seed, spec.Position, ConeLineCell, SaltCone, _coneVariants.Length)];
        return pick != null ? pick : _conePrefab;
    }

    private void PlaceCars()
    {
        foreach (CarSpec spec in _layout.Cars)
        {
            Vector2 start = spec.Loop.ToWorld(spec.S, 0f);
            TrafficCar prefab = spec.Kind == CarKind.Tractor ? CityVariants.Choose(_tractorVariants, _tractorPrefab, _tuning.seed, start, SaltTractor)
                : spec.Kind == CarKind.Van ? CityVariants.Choose(_vanVariants, _vanPrefab, _tuning.seed, start, SaltVan)
                : CityVariants.Choose(_sedanVariants, _sedanPrefab, _tuning.seed, start, SaltSedan);
            TrafficCar car = Instantiate(prefab, transform);
            Color[] palette = spec.Kind == CarKind.Tractor && _routeTuning.tractorColors != null && _routeTuning.tractorColors.Length > 0 ? _routeTuning.tractorColors : _routeTuning.carColors;
            car.Launch(this, spec.Loop, spec.S, 0, spec.Speed, palette[spec.ColorIndex % palette.Length]);
            _cars.Add(car);
        }
    }

    /// <summary>
    /// Puts a rival van on the streets (story 034): a van driving <paramref name="rail"/> from its start at
    /// <paramref name="speed"/>, painted <paramref name="color"/>. It is one of the city's cars, so it crashes like them.
    /// Vans taken off with <see cref="RemoveCar"/> are reused.
    /// </summary>
    public TrafficCar SpawnRival(ICarRail rail, float speed, Color color)
    {
        TrafficCar car = _spareRivals.Count > 0 ? _spareRivals.Pop() : Instantiate(_vanPrefab, transform);
        car.name = "Rival van";
        car.gameObject.SetActive(true);
        car.Launch(this, rail, 0f, 0, speed, color);
        _cars.Add(car);
        return car;
    }

    /// <summary>
    /// Takes a rival van off the streets, keeping it for the next <see cref="SpawnRival"/>. Never call it (nor SpawnRival)
    /// from inside the truck's step, which runs through the cars.
    /// </summary>
    public void RemoveCar(TrafficCar car)
    {
        if (car == null || !_cars.Remove(car)) return;
        car.gameObject.SetActive(false);
        _spareRivals.Push(car);
    }

    // ---- Running ----

    private Vector2 BodyCenter(Vector3 position, float heading) =>
        new Vector2(position.x, position.z) + new Vector2(Mathf.Sin(heading), Mathf.Cos(heading)) * _routeTuning.truckBodyCenterZ;

    // Half sizes of the truck's hit box turned to the world axes
    private Vector2 TruckHalf()
    {
        float cos = Mathf.Abs(Mathf.Cos(_truck.Heading)), sin = Mathf.Abs(Mathf.Sin(_truck.Heading));
        float w = _routeTuning.truckWidth, l = _routeTuning.truckLength;
        return new Vector2(w * cos + l * sin, w * sin + l * cos) / 2f;
    }

    private void OnTruckStepped(float dt)
    {
        RouteTuning t = _routeTuning;
        _speedFraction = Mathf.Abs(_truck.ForwardSpeed) / _truck.TopSpeed;
        Vector2 center = TruckCenter;
        bool low = _truck.FloorHeight < t.hazardMaxHeight;

        foreach (Hazard hazard in _hazards)
        {
            hazard.Tick(this, dt);
            if (low && (hazard.Origin - center).sqrMagnitude <= t.hazardReach * t.hazardReach) hazard.Interact(this, _truck, dt);
        }

        if (_truck.IsOffRoad && _truck.ForwardSpeed > t.rumbleMinSpeed && !_truck.IsAirborne && Roll() < t.rumbleRate * dt)
            _truck.Kick(t.rumbleKick * _speedFraction);

        DriveCars(dt, low);
        CollideWithSolids();
    }

    private void DriveCars(float dt, bool low)
    {
        foreach (TrafficCar car in _cars)
        {
            car.Simulate(TrafficPaused ? 0f : dt, false);
            if (low) CollideWithCar(car);
        }
        for (int i = 0; i < _cars.Count; i++)
            for (int j = i + 1; j < _cars.Count; j++)
                CrashResolver.CollideCars(_crash, _cars[i], _cars[j]);
    }

    private void CollideWithCar(TrafficCar car)
    {
        RouteTuning t = _routeTuning;
        CrashTuning c = _crash;
        Vector2 carPosition = car.WorldPosition;
        Vector2 truckPosition = TruckCenter;
        Vector2 carHalf = car.HitBox / 2f;
        Vector2 truckSize = new Vector2(t.truckWidth, t.truckLength);
        if (!CrashResolver.OverlapTruck(truckPosition, _truck.Heading, truckSize, new Rect(carPosition - carHalf, car.HitBox), out Vector2 normal, out float overlap, out float reach)) return;

        // Push apart along the axis of least overlap; the normal points from the truck to the car
        Vector2 contact = truckPosition + normal * (reach - overlap / 2f);

        // The lighter vehicle moves more; walls stop the truck afterwards in the same step
        float carMass = c.Mass(car.Kind);
        Vector2 truckMove = -normal * overlap * (carMass / (carMass + c.truckMass));
        _truck.Shift(new Vector3(truckMove.x, 0f, truckMove.y));
        car.Nudge(truckMove + normal * overlap);
        truckPosition += truckMove;

        Vector3 velocity = _truck.Velocity;
        Vector2 truckVelocity = new Vector2(velocity.x, velocity.z);
        Vector2 carVelocity = car.WorldVelocity;
        float closing = Vector2.Dot(truckVelocity - carVelocity, normal);
        if (closing > 0f)
        {
            bool crash = closing > t.carCrashSpeed && car.CooldownLeft <= 0f;
            CrashBody other = new CrashBody(carPosition, carVelocity, carMass, c.Inertia(carMass, car.HitBox));
            Vector2 size = new Vector2(t.truckWidth, t.truckLength);
            CrashResult result = CrashImpulse.Resolve(CrashResolver.TruckBody(c, size, truckPosition, truckVelocity), other, contact, normal, crash ? c.restitution : 0f, c.friction, c.spinScale);
            CrashResolver.HitTruck(_truck, c, result, contact, crash, closing, c.launchMinClosing);
            if (crash || car.Knocked) car.Knock(result.DeltaVelocityB, result.SpinB);
            else car.Speed = Mathf.Max(0f, car.Speed + Vector2.Dot(result.DeltaVelocityB, car.WorldVelocity.normalized));
            if (crash) ReportCrash();
        }
        car.CooldownLeft = t.carCrashCooldown;
    }

    // Buildings, walls and props are immovable bodies: the truck bounces off them with the car-crash impulse model
    private void CollideWithSolids()
    {
        RouteTuning t = _routeTuning;
        CrashTuning c = _crash;
        Vector2 half = TruckHalf();
        Vector2 center = TruckCenter;
        Vector2 size = new Vector2(t.truckWidth, t.truckLength);
        _layout.CollectSolids(new Rect(center - half, half * 2f), _solids);
        Vector2 forward = new Vector2(Mathf.Sin(_truck.Heading), Mathf.Cos(_truck.Heading));
        foreach (Rect solid in _solids)
        {
            if (!CrashResolver.OverlapTruck(center, _truck.Heading, size, solid, out Vector2 normal, out float overlap, out float reach)) continue;
            _truck.Shift(new Vector3(-normal.x * overlap, 0f, -normal.y * overlap));
            center -= normal * overlap;

            Vector3 velocity3 = _truck.Velocity;
            Vector2 velocity = new Vector2(velocity3.x, velocity3.z);
            float into = Vector2.Dot(velocity, normal);
            if (into <= 0f) continue;
            if (into <= _tuning.wallCrashSpeed)
            {
                _truck.Velocity = velocity3 - new Vector3(normal.x, 0f, normal.y) * into;
                continue;
            }

            // The wall meets the truck at its front on that side, so a glancing hit also turns it
            Vector2 contact = center + normal * reach + forward * c.fenceContactAhead;
            CrashBody wall = new CrashBody(contact, Vector2.zero, float.PositiveInfinity, float.PositiveInfinity);
            CrashResult result = CrashImpulse.Resolve(CrashResolver.TruckBody(c, size, center, velocity), wall, contact, normal, c.fenceRestitution, c.friction, c.spinScale);
            CrashResolver.HitTruck(_truck, c, result, contact, true, into, c.fenceLaunchMinClosing);
            ReportCrash();
        }
    }

    // Overlap of a box (centre, half sizes) with a rectangle: the axis of least overlap, as a normal pointing from the box to the rectangle
    private static bool Overlap(Vector2 center, Vector2 half, Rect solid, out Vector2 normal, out float overlap)
    {
        Vector2 delta = center - solid.center;
        Vector2 gap = half + solid.size / 2f - new Vector2(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        normal = Vector2.zero;
        overlap = 0f;
        if (gap.x <= 0f || gap.y <= 0f) return false;
        if (gap.x < gap.y)
        {
            normal = new Vector2(delta.x >= 0f ? -1f : 1f, 0f);
            overlap = gap.x;
        }
        else
        {
            normal = new Vector2(0f, delta.y >= 0f ? -1f : 1f);
            overlap = gap.y;
        }
        return true;
    }

    private void ReportCrash()
    {
        CrashCount++;
        OnCrashed?.Invoke();
    }
}
