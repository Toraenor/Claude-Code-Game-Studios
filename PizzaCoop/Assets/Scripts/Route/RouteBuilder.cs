using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>What the truck ran into.</summary>
public enum CrashKind { Fence, CarRear, CarSide }

/// <summary>
/// Builds and runs the route: a seeded, curved road with shoulders, fences, hazards, traffic and decor.
/// Implements story-002 (design/game-brief.md, MVP feature 4), ported from generate(), buildWorld()
/// and roadCollisions() in prototypes/pizza-rush-2/index.html.
/// It is the truck's <see cref="IRoadSurface"/> (curved centre line, ramp heights: the adapter of the old one-dimensional road
/// to the free-space surface) and the <see cref="IDriveWorld"/> and <see cref="ICarRail"/> of its hazards and cars. The layout is
/// generated once from <see cref="RouteTuning.seed"/>; only the hazards, cars and decor near the
/// truck exist as objects, taken from pools. Hazard and crash effects are applied inside the truck's
/// fixed step (<see cref="TruckController.OnStepped"/>), so they appear in its velocity change.
/// </summary>
public class RouteBuilder : MonoBehaviour, IRoadSurface, IDriveWorld, ICarRail
{
    [SerializeField] private RouteTuning _tuning;
    [Tooltip("Crash tuning: masses and impulse model (Assets/Data/CrashTuning.asset).")]
    [SerializeField] private CrashTuning _crash;
    [Tooltip("Scene link: the truck that drives this route.")]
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

    [Header("Decor prefabs (trees, bushes, hay ...)")]
    [SerializeField] private GameObject[] _decorPrefabs;

    [Header("Looks (optional lists, as in the city: picked by a hash of the seed and the position, never by the route's random stream; empty = the single prefab above)")]
    [SerializeField] private Pothole[] _potholeVariants;
    [SerializeField] private SpeedBump[] _speedBumpVariants;
    [SerializeField] private Cone[] _coneVariants;
    [SerializeField] private OilSlick[] _oilVariants;
    [SerializeField] private Ramp[] _rampVariants;
    [SerializeField] private TrafficCar[] _sedanVariants;
    [SerializeField] private TrafficCar[] _vanVariants;
    [SerializeField] private TrafficCar[] _tractorVariants;

    [Header("Road parts built from the seed")]
    [SerializeField] private MeshFilter _gravel;
    [SerializeField] private MeshFilter _asphalt;
    [SerializeField] private MeshFilter _markings;
    [SerializeField] private MeshFilter _finishDark;
    [SerializeField] private MeshFilter _fence;
    [Tooltip("Arch over the finish line.")]
    [SerializeField] private Transform _finishArch;
    [Tooltip("Large ground plane that follows the truck.")]
    [SerializeField] private Transform _ground;

    private class HazardSpawn
    {
        public Hazard Prefab;
        public float S, Lateral, Yaw;
        public Hazard Live;
        public bool Retired;
    }

    private class CarSpawn
    {
        public TrafficCar Prefab;
        public float S, BaseSpeed;
        public int Lane;
        public Color Color;
        public TrafficCar Live;
        public bool Retired;
    }

    private class DecorSlot
    {
        public readonly GameObject[] Objects = new GameObject[2];
        public readonly int[] PrefabIndex = new int[2];
    }

    private class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();
    }

    private readonly List<HazardSpawn> _hazards = new List<HazardSpawn>();
    private readonly List<CarSpawn> _cars = new List<CarSpawn>();
    private readonly List<TrafficCar> _liveCars = new List<TrafficCar>();
    private readonly Dictionary<Component, Stack<Component>> _pool = new Dictionary<Component, Stack<Component>>();
    private readonly Dictionary<int, DecorSlot> _decor = new Dictionary<int, DecorSlot>();
    private readonly List<int> _decorExpired = new List<int>();
    private Stack<GameObject>[] _decorPools;
    private readonly List<Mesh> _meshes = new List<Mesh>();
    private float[] _rampStarts;
    private RouteRandom _random;
    private int _decorLow = int.MaxValue;
    private int _decorHigh = int.MinValue;
    private float _speedFraction;

    /// <summary>The tuning this route is built from.</summary>
    public RouteTuning Tuning => _tuning;

    /// <summary>The crash tuning (masses, impulse model, car tumbling).</summary>
    public CrashTuning Crash => _crash;

    /// <summary>The truck on this route.</summary>
    public TruckController Truck => _truck;

    /// <summary>Distance along the route (world z) of the middle of the truck's hit box.</summary>
    public float TruckS { get; private set; }

    /// <summary>The same at the start of the truck's last fixed step.</summary>
    public float PreviousTruckS { get; private set; }

    /// <summary>The truck's speed as a share of its top speed, measured at the start of this step's interactions.</summary>
    public float SpeedFraction => _speedFraction;

    /// <summary>Distance of the truck's origin along the route as a share of the whole route, 0..1.</summary>
    public float Progress => Mathf.Clamp01(_truck.Position.z / _tuning.routeLength);

    /// <summary>While true the traffic holds still (the start countdown and the join screen, story 004).</summary>
    public bool TrafficPaused { get; set; }

    /// <summary>Start distances of the ramps in metres, in order.</summary>
    public IReadOnlyList<float> RampStarts => _rampStarts;

    /// <summary>Crashes so far (fence, car back, car side).</summary>
    public int CrashCount { get; private set; }

    /// <summary>Raised when the truck crashes.</summary>
    public event System.Action<CrashKind> OnCrashed;

    /// <summary>World x of the road centre at distance z along the route.</summary>
    public float CenterX(float z) => CenterXAt(_tuning, z);

    /// <summary>Half the asphalt width in metres.</summary>
    public float HalfWidth => _tuning.RoadHalf;

    /// <summary>Road heading as dx/dz at distance s (finite difference over 1 m).</summary>
    public float Slope(float s) => CenterX(s + 0.5f) - CenterX(s - 0.5f);

    /// <summary>Surface height at distance z: up the slope of a ramp, 0 elsewhere.</summary>
    public float HeightAt(float z)
    {
        for (int i = 0; i < _rampStarts.Length; i++)
            if (z >= _rampStarts[i] && z <= _rampStarts[i] + _tuning.rampLength)
                return (z - _rampStarts[i]) / _tuning.rampLength * _tuning.rampHeight;
        return 0f;
    }

    /// <inheritdoc/>
    public float Roll() => _random.Next();

    /// <inheritdoc/>
    public Vector2 TruckCenter => new Vector2(_truck.Position.x, TruckS);

    /// <inheritdoc/>
    public Vector2 PreviousTruckCenter => new Vector2(_truck.PreviousPosition.x, PreviousTruckS);

    // ---- IRoadSurface: the centre line and the ramps, seen from any point ----

    /// <inheritdoc/>
    public SurfaceKind KindAt(Vector2 position, float edgeMargin) =>
        Mathf.Abs(position.x - CenterX(position.y)) > HalfWidth - edgeMargin ? SurfaceKind.Sidewalk : SurfaceKind.Asphalt;

    /// <inheritdoc/>
    public float HeightAt(Vector2 position) => HeightAt(position.y);

    /// <inheritdoc/>
    public float OffroadSpeedScale(SurfaceKind kind) => 1f;

    /// <inheritdoc/>
    public bool TryGetGuideHeading(Vector2 position, out float heading)
    {
        heading = RoadHeading(position.y);
        return true;
    }

    /// <inheritdoc/>
    public void NearestRoad(Vector2 position, out Vector2 point, out float heading)
    {
        point = new Vector2(CenterX(position.y), position.y);
        heading = RoadHeading(position.y);
    }

    // Road heading at z from the centre line (finite difference over 1 m)
    private float RoadHeading(float z) => Mathf.Atan(CenterX(z + 1f) - CenterX(z));

    // ---- ICarRail: the centre line, three lanes ----

    /// <inheritdoc/>
    public Vector2 ToWorld(float s, float offset) => new Vector2(CenterX(s) + offset, s);

    /// <inheritdoc/>
    public void ToRail(Vector2 world, out float s, out float offset)
    {
        s = world.y;
        offset = world.x - CenterX(world.y);
    }

    /// <inheritdoc/>
    public Vector2 Direction(float s) => new Vector2(Slope(s), 1f);

    /// <inheritdoc/>
    public float HitBoxYaw(float s) => 0f;

    /// <inheritdoc/>
    public float LaneOffset(int lane) => lane * _tuning.laneWidth;

    /// <inheritdoc/>
    public int NearestLane(float offset) => Mathf.Clamp(Mathf.RoundToInt(offset / _tuning.laneWidth), -1, 1);

    /// <inheritdoc/>
    public void ConfineCar(ref Vector2 position, ref Vector2 velocity, Vector2 hitBox, float bounce)
    {
        // The fence: the car's side may not pass it
        float limit = _tuning.RoadHalf + _tuning.shoulder - hitBox.x / 2f;
        float rel = position.x - CenterX(position.y);
        if (Mathf.Abs(rel) <= limit) return;
        float side = Mathf.Sign(rel);
        position.x = CenterX(position.y) + side * limit;
        if (velocity.x * side > 0f) velocity.x = -velocity.x * bounce;
    }

    /// <summary>The road centre line: bends grow from curveStart to curveEnd along the route.</summary>
    public static float CenterXAt(RouteTuning t, float z)
    {
        float amplitude = Mathf.Lerp(t.curveStart, t.curveEnd, Mathf.Clamp01(z / t.routeLength));
        return amplitude * (t.curveLongWeight * Mathf.Sin(z / t.curveLongScale + t.curveLongPhase)
                          + t.curveShortWeight * Mathf.Sin(z / t.curveShortScale));
    }

    /// <summary>Counts a crash and tells listeners.</summary>
    public void ReportCrash(CrashKind kind)
    {
        CrashCount++;
        OnCrashed?.Invoke(kind);
    }

    private void Awake()
    {
        bool missing = _tuning == null || _crash == null || _truck == null || _potholePrefab == null || _speedBumpPrefab == null
            || _conePrefab == null || _oilPrefab == null || _rampPrefab == null || _sedanPrefab == null
            || _vanPrefab == null || _tractorPrefab == null || _decorPrefabs == null || _decorPrefabs.Length == 0
            || _gravel == null || _asphalt == null || _markings == null || _finishDark == null || _fence == null
            || _finishArch == null || _ground == null;
        if (missing)
        {
            Debug.LogError("RouteBuilder: a reference is not assigned (tuning, crash tuning, truck, a hazard, car or decor prefab, or a road part). Use the Route prefab (Assets/Prefabs/Route.prefab) and link the truck in the scene.", this);
            enabled = false;
            return;
        }

        _random = new RouteRandom(_tuning.seed);
        Generate();
        BuildRoadMeshes();
        _finishArch.position = new Vector3(CenterX(_tuning.routeLength), 0f, _tuning.routeLength);
        _finishArch.rotation = Quaternion.Euler(0f, Mathf.Atan(Slope(_tuning.routeLength)) * Mathf.Rad2Deg, 0f);
        _decorPools = new Stack<GameObject>[_decorPrefabs.Length];
        for (int i = 0; i < _decorPools.Length; i++) _decorPools[i] = new Stack<GameObject>();
    }

    private void OnEnable() => _truck.OnStepped += OnTruckStepped;

    private void OnDisable() => _truck.OnStepped -= OnTruckStepped;

    private void Start()
    {
        MeasureTruck();
        RefreshAlive();
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in _meshes) Destroy(mesh);
    }

    // ---- Layout from the seed ----

    private void Generate()
    {
        RouteTuning t = _tuning;
        float length = t.routeLength;
        float lane = t.laneWidth;
        RouteRandom rng = new RouteRandom(t.seed);

        _rampStarts = new float[t.rampCount];
        for (int i = 0; i < t.rampCount; i++)
        {
            _rampStarts[i] = length * (t.rampFirstAt + i * t.rampSpacing) + rng.Next() * t.rampJitter;
            _hazards.Add(new HazardSpawn { Prefab = CityVariants.Choose(_rampVariants, _rampPrefab, t.seed, new Vector2(_rampStarts[i], 0f), 31), S = _rampStarts[i] });
        }

        float s = t.firstHazardS;
        while (s < length - t.endClearance)
        {
            float progress = s / length;
            float roll = rng.Next();
            int laneIndex = Mathf.FloorToInt(rng.Next() * 3f) - 1;
            if (!NearRamp(s))
            {
                if (progress > t.speedBumpFrom && roll < t.speedBumpRoll)
                    _hazards.Add(new HazardSpawn { Prefab = CityVariants.Choose(_speedBumpVariants, _speedBumpPrefab, t.seed, new Vector2(s, 0f), 32), S = s });
                else if (progress > t.oilFrom && roll < t.oilRoll)
                    _hazards.Add(new HazardSpawn { Prefab = CityVariants.Choose(_oilVariants, _oilPrefab, t.seed, new Vector2(s, laneIndex), 33), S = s, Lateral = laneIndex * lane, Yaw = rng.Next() * t.hazardYawRange });
                else if (roll < t.potholeRoll)
                {
                    float lateral = laneIndex * lane + (rng.Next() - 0.5f) * t.potholeScatter;
                    _hazards.Add(new HazardSpawn { Prefab = CityVariants.Choose(_potholeVariants, _potholePrefab, t.seed, new Vector2(s, laneIndex), 34), S = s, Lateral = lateral, Yaw = rng.Next() * t.hazardYawRange });
                }
                else if (roll < t.coneRoll)
                {
                {
                    Cone cone = CityVariants.Choose(_coneVariants, _conePrefab, t.seed, new Vector2(s, laneIndex), 35);
                    for (int k = 0; k < t.coneCount; k++)
                        _hazards.Add(new HazardSpawn
                        {
                            Prefab = cone,
                            S = s + k * t.coneSpacing,
                            Lateral = laneIndex * lane + (k - (t.coneCount - 1) / 2f) * t.coneStagger,
                        });
                }
                }
                else
                {
                    bool tractor = progress > t.tractorFrom && rng.Next() < t.tractorChance;
                    bool van = !tractor && rng.Next() < t.vanChance;
                    float baseSpeed = tractor ? t.tractorSpeed : rng.Range(t.carSpeedMin, t.carSpeedMax);
                    int colorIndex = rng.Index(t.carColors.Length);   // one draw either way, so the route stays the same
                    _cars.Add(new CarSpawn
                    {
                        Prefab = tractor ? CityVariants.Choose(_tractorVariants, _tractorPrefab, t.seed, new Vector2(s, laneIndex), 36)
                            : van ? CityVariants.Choose(_vanVariants, _vanPrefab, t.seed, new Vector2(s, laneIndex), 37)
                            : CityVariants.Choose(_sedanVariants, _sedanPrefab, t.seed, new Vector2(s, laneIndex), 38),
                        S = s,
                        Lane = laneIndex,
                        BaseSpeed = baseSpeed,
                        Color = tractor && t.tractorColors != null && t.tractorColors.Length > 0 ? t.tractorColors[colorIndex % t.tractorColors.Length] : t.carColors[colorIndex],
                    });
                }
            }
            s += Mathf.Lerp(t.gapStart, t.gapEnd, progress) * (1f - t.gapJitter + 2f * t.gapJitter * rng.Next());
        }
    }

    private bool NearRamp(float s)
    {
        foreach (float start in _rampStarts)
            if (s > start - _tuning.rampClearance && s < start + _tuning.rampLength + _tuning.rampClearance) return true;
        return false;
    }

    // ---- Road meshes ----

    private void BuildRoadMeshes()
    {
        RouteTuning t = _tuning;
        float half = t.RoadHalf, outer = half + t.shoulder, layer = t.layerHeight;
        float s0 = -t.roadBehindStart, s1 = t.routeLength + t.roadBeyondFinish;

        MeshData gravel = new MeshData(), asphalt = new MeshData(), markings = new MeshData(), dark = new MeshData(), fence = new MeshData();
        AddStrip(gravel, s0, s1, -outer, outer, 0f);
        AddStrip(asphalt, s0, s1, -half, half, layer);

        float lineY = layer * 2f;
        AddStrip(markings, s0, s1, -half + t.edgeLineInset, -half + t.edgeLineInset + t.edgeLineWidth, lineY);
        AddStrip(markings, s0, s1, half - t.edgeLineInset - t.edgeLineWidth, half - t.edgeLineInset, lineY);
        for (float s = s0; s < t.routeLength; s += t.dashPeriod)
            foreach (float x in new[] { -t.laneWidth / 2f, t.laneWidth / 2f })
                AddStrip(markings, s, s + t.dashLength, x - t.dashWidth / 2f, x + t.dashWidth / 2f, lineY);
        AddStrip(markings, 0f, t.startLineDepth, -half, half, lineY);
        AddStrip(markings, t.routeLength, t.routeLength + t.lineDepth, -half, half, lineY);
        AddStrip(dark, t.routeLength + t.finishStripeStep, t.routeLength + t.finishStripeStep + t.lineDepth, -half, half, lineY);

        AddWall(fence, s0, s1, -outer, 0f, t.fenceHeight);
        AddWall(fence, s0, s1, outer, 0f, t.fenceHeight);

        Apply(_gravel, gravel, "Gravel");
        Apply(_asphalt, asphalt, "Asphalt");
        Apply(_markings, markings, "Markings");
        Apply(_finishDark, dark, "FinishDark");
        Apply(_fence, fence, "Fence");
    }

    // A flat strip between two lateral offsets, following the centre line, facing up
    private void AddStrip(MeshData m, float s0, float s1, float xa, float xb, float y)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / _tuning.meshStep));
        int first = m.Vertices.Count;
        for (int i = 0; i <= steps; i++)
        {
            float s = Mathf.Lerp(s0, s1, i / (float)steps);
            float c = CenterX(s);
            m.Vertices.Add(new Vector3(c + xa, y, s));
            m.Vertices.Add(new Vector3(c + xb, y, s));
        }
        for (int i = 0; i < steps; i++)
        {
            int a0 = first + i * 2, b0 = a0 + 1, a1 = a0 + 2, b1 = a0 + 3;
            m.Triangles.AddRange(new[] { a0, a1, b0, b0, a1, b1 });
        }
    }

    // A vertical wall at a lateral offset, visible from both sides
    private void AddWall(MeshData m, float s0, float s1, float x, float y0, float y1)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / _tuning.meshStep));
        for (int face = 0; face < 2; face++)
        {
            int first = m.Vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)steps);
                float c = CenterX(s);
                m.Vertices.Add(new Vector3(c + x, y0, s));
                m.Vertices.Add(new Vector3(c + x, y1, s));
            }
            for (int i = 0; i < steps; i++)
            {
                int b0 = first + i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                if (face == 0) m.Triangles.AddRange(new[] { b0, t0, b1, b1, t0, t1 });
                else m.Triangles.AddRange(new[] { b0, b1, t0, t0, b1, t1 });
            }
        }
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

    // ---- Running ----

    private void MeasureTruck()
    {
        float centre = _tuning.truckBodyCenterZ;
        TruckS = _truck.Position.z + centre;
        PreviousTruckS = _truck.PreviousPosition.z + centre;
        _speedFraction = Mathf.Abs(_truck.ForwardSpeed) / _truck.TopSpeed;
    }

    private void OnTruckStepped(float dt)
    {
        MeasureTruck();
        RefreshAlive();
        _ground.position = new Vector3(_truck.Position.x, -_tuning.layerHeight, _truck.Position.z);

        foreach (HazardSpawn spawn in _hazards)
            if (spawn.Live != null) spawn.Live.Tick(this, dt);

        CollideWithFence();
        bool low = _truck.FloorHeight < _tuning.hazardMaxHeight;
        if (_truck.IsOffRoad && _truck.ForwardSpeed > _tuning.rumbleMinSpeed && !_truck.IsAirborne && Roll() < _tuning.rumbleRate * dt)
            _truck.Kick(_tuning.rumbleKick * _speedFraction);

        if (low)
            foreach (HazardSpawn spawn in _hazards)
                if (spawn.Live != null && Mathf.Abs(spawn.S - TruckS) <= _tuning.hazardReach)
                    spawn.Live.Interact(this, _truck, dt);

        DriveCars(dt, low);
    }

    // The fence is an immovable body: the truck bounces off it with the same impulse model as in a car crash
    private void CollideWithFence()
    {
        RouteTuning t = _tuning;
        CrashTuning c = _crash;
        float z = _truck.Position.z;
        float centre = CenterX(z);
        float rel = _truck.Position.x - centre;
        float limit = t.RoadHalf + t.shoulder - t.truckWidth / 2f;
        if (Mathf.Abs(rel) <= limit) return;

        float side = Mathf.Sign(rel);
        Vector2 normal = new Vector2(1f, -Slope(z)).normalized * side;   // across the road, towards the fence
        Vector3 velocity = _truck.Velocity;
        Vector2 truckVelocity = new Vector2(velocity.x, velocity.z);
        float into = Vector2.Dot(truckVelocity, normal);
        Vector2 truckPosition = new Vector2(_truck.Position.x, TruckS);
        _truck.Shift(new Vector3(centre + side * limit - _truck.Position.x, 0f, 0f));
        if (into <= t.fenceCrashSpeed)
        {
            _truck.Velocity = velocity - new Vector3(normal.x, 0f, normal.y) * Mathf.Max(0f, into);
            return;
        }

        // The fence meets the truck at its front corner on that side, so the hit also turns it
        Vector2 forward = new Vector2(Mathf.Sin(_truck.Heading), Mathf.Cos(_truck.Heading));
        Vector2 contact = truckPosition + normal * (t.truckWidth / 2f) + forward * c.fenceContactAhead;
        CrashBody fence = new CrashBody(contact, Vector2.zero, float.PositiveInfinity, float.PositiveInfinity);
        CrashResult result = CrashImpulse.Resolve(CrashResolver.TruckBody(c, new Vector2(t.truckWidth, t.truckLength), truckPosition, truckVelocity), fence, contact, normal, c.fenceRestitution, c.friction, c.spinScale);
        CrashResolver.HitTruck(_truck, c, result, contact, true, into, c.fenceLaunchMinClosing);
        _truck.Heading = Mathf.Lerp(_truck.Heading, Mathf.Atan(Slope(z)), t.fenceHeadingBlend);
        ReportCrash(CrashKind.Fence);
    }

    private void DriveCars(float dt, bool low)
    {
        RouteTuning t = _tuning;
        _liveCars.Clear();
        foreach (CarSpawn spawn in _cars)
        {
            if (spawn.Retired) continue;
            if (spawn.Live == null)
            {
                if (TruckS <= spawn.S - t.carActivateDistance) continue;
                spawn.Live = Take(spawn.Prefab);
                spawn.Live.Launch(this, this, spawn.S, spawn.Lane, spawn.BaseSpeed, spawn.Color);
            }

            TrafficCar car = spawn.Live;
            car.Simulate(TrafficPaused ? 0f : dt, Progress > t.laneChangeFrom);
            if (car.S < TruckS - t.behindDistance)
            {
                Release(spawn.Prefab, car);
                spawn.Live = null;
                spawn.Retired = true;
                continue;
            }
            _liveCars.Add(car);
            if (low) CollideWithCar(car);
        }

        for (int i = 0; i < _liveCars.Count; i++)
            for (int j = i + 1; j < _liveCars.Count; j++)
                CrashResolver.CollideCars(_crash, _liveCars[i], _liveCars[j]);
    }

    private void CollideWithCar(TrafficCar car)
    {
        RouteTuning t = _tuning;
        CrashTuning c = _crash;
        Vector2 carPosition = car.WorldPosition;
        Vector2 truckPosition = new Vector2(_truck.Position.x, TruckS);
        Vector2 carHalf = car.HitBox / 2f;
        if (!CrashResolver.OverlapTruck(truckPosition, _truck.Heading, new Vector2(t.truckWidth, t.truckLength), new Rect(carPosition - carHalf, car.HitBox), out Vector2 normal, out float overlap, out float reach)) return;

        // Push apart along the axis of least overlap; the normal points from the truck to the car
        bool alongRoad = Mathf.Abs(normal.y) > Mathf.Abs(normal.x);
        Vector2 contact = truckPosition + normal * (reach - overlap / 2f);

        // The lighter vehicle moves more. The fence stops the truck, and the car takes up what the truck cannot move,
        // so the truck is never pinned between a car and the fence.
        float carMass = c.Mass(car.Kind);
        Vector2 truckMove = -normal * overlap * (carMass / (carMass + c.truckMass));
        float limit = t.RoadHalf + t.shoulder - t.truckWidth / 2f;
        float rel = truckPosition.x + truckMove.x - CenterX(_truck.Position.z);
        if (Mathf.Abs(rel) > limit) truckMove.x -= rel - Mathf.Sign(rel) * limit;
        _truck.Shift(new Vector3(truckMove.x, 0f, truckMove.y));
        car.Nudge(truckMove + normal * overlap);

        Vector3 velocity = _truck.Velocity;
        Vector2 truckVelocity = new Vector2(velocity.x, velocity.z);
        Vector2 carVelocity = car.WorldVelocity;
        float closing = Vector2.Dot(truckVelocity - carVelocity, normal);
        if (closing > 0f)
        {
            // Hard hits bounce and count as a crash; below the crash speed the contact is soft: the speeds just even out
            bool crash = closing > t.carCrashSpeed && car.CooldownLeft <= 0f;
            CrashBody other = new CrashBody(carPosition, carVelocity, carMass, c.Inertia(carMass, car.HitBox));
            CrashResult result = CrashImpulse.Resolve(CrashResolver.TruckBody(c, new Vector2(t.truckWidth, t.truckLength), truckPosition, truckVelocity), other, contact, normal, crash ? c.restitution : 0f, c.friction, c.spinScale);
            CrashResolver.HitTruck(_truck, c, result, contact, crash, closing, c.launchMinClosing);
            if (crash || car.Knocked) car.Knock(result.DeltaVelocityB, result.SpinB);
            else car.Speed = Mathf.Max(0f, car.Speed + result.DeltaVelocityB.y);
            if (crash) ReportCrash(alongRoad ? CrashKind.CarRear : CrashKind.CarSide);
        }
        car.CooldownLeft = t.carCrashCooldown;
    }

    // ---- Pooling: only what is near the truck exists ----

    private void RefreshAlive()
    {
        RouteTuning t = _tuning;
        float low = TruckS - t.behindDistance, high = TruckS + t.aheadDistance;
        foreach (HazardSpawn spawn in _hazards)
        {
            if (spawn.Retired) continue;
            if (spawn.S < low)
            {
                if (spawn.Live != null) Release(spawn.Prefab, spawn.Live);
                spawn.Live = null;
                spawn.Retired = true;
            }
            else if (spawn.S <= high && spawn.Live == null)
            {
                spawn.Live = Take(spawn.Prefab);
                spawn.Live.Place(this, new Vector2(CenterX(spawn.S) + spawn.Lateral, spawn.S), new Vector2(Slope(spawn.S), 1f), spawn.Yaw, HalfWidth);
            }
        }
        RefreshDecor(low, high);
    }

    private T Take<T>(T prefab) where T : Component
    {
        if (_pool.TryGetValue(prefab, out Stack<Component> stack) && stack.Count > 0)
        {
            T reused = (T)stack.Pop();
            reused.gameObject.SetActive(true);
            return reused;
        }
        return Instantiate(prefab, transform);
    }

    private void Release(Component prefab, Component instance)
    {
        instance.gameObject.SetActive(false);
        if (!_pool.TryGetValue(prefab, out Stack<Component> stack))
        {
            stack = new Stack<Component>();
            _pool[prefab] = stack;
        }
        stack.Push(instance);
    }

    // Decor slots sit at fixed distances along the route, one object per side; their look comes from the seed
    private void RefreshDecor(float low, float high)
    {
        RouteTuning t = _tuning;
        int minSlot = Mathf.FloorToInt(-t.roadBehindStart / t.decorSpacing);
        int maxSlot = Mathf.FloorToInt((t.routeLength + t.roadBeyondFinish) / t.decorSpacing);
        int first = Mathf.Max(minSlot, Mathf.FloorToInt(low / t.decorSpacing));
        int last = Mathf.Min(maxSlot, Mathf.FloorToInt(high / t.decorSpacing));
        if (first == _decorLow && last == _decorHigh) return;
        _decorLow = first;
        _decorHigh = last;

        _decorExpired.Clear();
        foreach (KeyValuePair<int, DecorSlot> pair in _decor)
            if (pair.Key < first || pair.Key > last) _decorExpired.Add(pair.Key);
        foreach (int index in _decorExpired)
        {
            DecorSlot slot = _decor[index];
            for (int side = 0; side < 2; side++)
            {
                slot.Objects[side].SetActive(false);
                _decorPools[slot.PrefabIndex[side]].Push(slot.Objects[side]);
            }
            _decor.Remove(index);
        }
        for (int index = first; index <= last; index++)
            if (!_decor.ContainsKey(index)) _decor[index] = CreateDecorSlot(index);
    }

    private DecorSlot CreateDecorSlot(int index)
    {
        RouteTuning t = _tuning;
        DecorSlot slot = new DecorSlot();
        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1f : 1f;
            RouteRandom rng = new RouteRandom(unchecked(_tuning.seed * 73856093 ^ index * 19349663 ^ (side + 1) * 83492791));
            int prefabIndex = rng.Index(_decorPrefabs.Length);
            float s = index * t.decorSpacing + rng.Range(0f, t.decorSpacing);
            float lateral = sign * (t.RoadHalf + t.shoulder + rng.Range(t.decorOffsetMin, t.decorOffsetMax));
            float yaw = rng.Range(0f, 360f);

            Stack<GameObject> pool = _decorPools[prefabIndex];
            GameObject instance;
            if (pool.Count > 0) { instance = pool.Pop(); instance.SetActive(true); }
            else instance = Instantiate(_decorPrefabs[prefabIndex], transform);
            instance.transform.SetPositionAndRotation(new Vector3(CenterX(s) + lateral, 0f, s), Quaternion.Euler(0f, yaw, 0f));
            slot.Objects[side] = instance;
            slot.PrefabIndex[side] = prefabIndex;
        }
        return slot;
    }
}
