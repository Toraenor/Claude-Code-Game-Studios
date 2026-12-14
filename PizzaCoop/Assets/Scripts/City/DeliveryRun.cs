using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The city's delivery run. Implements story-008 (design/game-brief.md, MVP feature 4 revised after play, and
/// Goal and fail state): a series of destinations on the city's streets, one active at a time and shown by a tall
/// beacon; a hard timer that gets more time with each delivery; delivery by entering the active zone slowly while a
/// boxed pizza stands in the rack. All deliveries made before the timer reaches 0 is a win, the timer reaching 0 first
/// a loss. <see cref="GameRun"/> holds it (disabled) until the countdown ends, and shows the end screen when it ends.
/// When the run ends the truck is locked: it brakes to a stop and ignores the driver.
/// </summary>
[DefaultExecutionOrder(50)]   // after CityBuilder, which makes the layout in its Awake
public class DeliveryRun : DriveRun
{
    [SerializeField] private DeliveryTuning _tuning;
    [Tooltip("The tall marker shown at the active destination (Assets/Prefabs/Beacon.prefab). May have a 'Zone' child, scaled to the zone.")]
    [SerializeField] private GameObject _beaconPrefab;
    [Tooltip("The customer who waits at each stop (Assets/Prefabs/Customer.prefab, story-012). One is spawned per stop; only the active stop's is shown. Optional: without it the stops have no customer.")]
    [SerializeField] private Customer _customerPrefab;
    [Tooltip("Scene link: the city the destinations lie in.")]
    [SerializeField] private CityBuilder _city;
    [Tooltip("Scene link: the kitchen whose rack the pizzas are delivered from.")]
    [SerializeField] private Kitchen _kitchen;

    private readonly List<Vector2> _spots = new List<Vector2>();
    private readonly List<float> _allowances = new List<float>();
    private bool _prepared;
    private bool _orderCountChecked;
    private bool _errorLogged;
    private float _timeLeft;
    private Transform _beacon;

    /// <summary>Raised after a delivery with how many are done and the seconds added to the timer for the next trip (0 after the last).</summary>
    public event System.Action<int, float> OnDelivered;

    /// <summary>Driving (the timer counts down), won (<see cref="RunState.Finished"/>) or lost (<see cref="RunState.TimedOut"/>).</summary>
    public RunState State { get; private set; } = RunState.Running;

    /// <summary>Deliveries made so far.</summary>
    public int Delivered { get; private set; }

    /// <summary>Deliveries in the run.</summary>
    public int Total => _tuning.deliveries;

    /// <summary>Seconds left on the timer (never below 0).</summary>
    public float TimeLeft
    {
        get
        {
            Prepare();
            return _timeLeft;
        }
    }

    /// <summary>True while the truck is in the active zone, slow enough, and no boxed pizza stands in the rack.</summary>
    public bool WaitingForPizza { get; private set; }

    /// <summary>True while the truck is in the active zone but going too fast to deliver.</summary>
    public bool TooFast { get; private set; }

    /// <summary>The truck being driven.</summary>
    public TruckController Truck => _city.Truck;

    /// <summary>The delivery values.</summary>
    public DeliveryTuning Tuning => _tuning;

    /// <summary>True while a destination is active (not after the last delivery).</summary>
    public bool HasCurrent => Prepared && Delivered < _spots.Count;

    /// <summary>True while there is a destination after the active one.</summary>
    public bool HasNext => Prepared && Delivered + 1 < _spots.Count;

    /// <summary>The active destination on the ground (x, z in world metres).</summary>
    public Vector2 Current => SpotAt(Delivered);

    /// <summary>The destination after the active one (x, z); the active one when there is none.</summary>
    public Vector2 Next => SpotAt(Delivered + 1);

    /// <summary>Straight-line distance in metres from the truck to a point on the ground.</summary>
    public float DistanceTo(Vector2 spot) => Vector2.Distance(new Vector2(_city.Truck.Position.x, _city.Truck.Position.z), spot);

    /// <inheritdoc/>
    public override bool TrafficPaused
    {
        get => _city != null && _city.TrafficPaused;
        set { if (_city != null) _city.TrafficPaused = value; }
    }

    private bool Prepared
    {
        get
        {
            Prepare();
            return _prepared;
        }
    }

    // The spot of a delivery, the last one past the end; zero when the run could not be set up
    private Vector2 SpotAt(int index)
    {
        Prepare();
        return _spots.Count == 0 ? Vector2.zero : _spots[Mathf.Min(index, _spots.Count - 1)];
    }

    private void Awake()
    {
        Prepare();
    }

    // Picks the destinations and the time each trip is worth, and shows the first beacon. Safe to call again.
    // Called by Awake and by anything that asks early, because GameRun keeps this component disabled until the countdown ends.
    private void Prepare()
    {
        if (_prepared) return;
        if (_tuning == null || _beaconPrefab == null || _city == null || _kitchen == null || _city.Layout == null || _city.Truck == null)
        {
            if (!_errorLogged)
                Debug.LogError("DeliveryRun: the tuning, the beacon prefab, the city (with its layout and truck) or the kitchen is not assigned. Use the DeliveryRun prefab (Assets/Prefabs/DeliveryRun.prefab) and link the city and the kitchen in the scene.", this);
            _errorLogged = true;
            enabled = false;
            return;
        }
        _prepared = true;

        PickSpots();
        Vector2 start = _city.Layout.Start;
        // The first destination gives the starting time; each delivery then adds the time of the trip to the next
        for (int i = 0; i < _spots.Count; i++)
            _allowances.Add(Allowance(Vector2.Distance(i == 0 ? start : _spots[i - 1], _spots[i])));
        _timeLeft = _allowances[0];

        _beacon = Instantiate(_beaconPrefab, Vector3.zero, Quaternion.identity).transform;
        Transform zone = _beacon.Find("Zone");
        if (zone != null) zone.localScale = new Vector3(_tuning.zoneRadius * 2f, zone.localScale.y, _tuning.zoneRadius * 2f);
        PlaceBeacon();
        SpawnCustomers();
    }

    // One customer per stop (story-012); each shows itself while its stop is active and reads this run, so nothing else here depends on them
    private void SpawnCustomers()
    {
        if (_customerPrefab == null)
        {
            Debug.LogWarning("DeliveryRun: no customer prefab assigned (Assets/Prefabs/Customer.prefab); the stops have no customer.", this);
            return;
        }
        for (int i = 0; i < _spots.Count; i++)
            Instantiate(_customerPrefab, Vector3.zero, Quaternion.identity).Bind(this, _city, i, _spots[i]);
    }

    private void FixedUpdate()
    {
        if (State != RunState.Running) return;
        if (!_orderCountChecked)
        {
            _orderCountChecked = true;
            if (_kitchen.Orders != null && _kitchen.Orders.Orders.Count < _tuning.deliveries)
                Debug.LogWarning("DeliveryRun: the kitchen takes " + _kitchen.Orders.Orders.Count + " orders but the run has " + _tuning.deliveries + " deliveries; it cannot be won.", this);
        }
        _timeLeft -= Time.fixedDeltaTime;
        CheckZone();
        // The delivery is checked first: reaching the zone on the last step still counts
        if (State == RunState.Running && _timeLeft <= 0f)
        {
            _timeLeft = 0f;
            End(RunState.TimedOut);
        }
    }

    // In the zone and slow enough: one boxed pizza leaves the rack, or the HUD is told the rack is empty
    private void CheckZone()
    {
        TruckController truck = _city.Truck;
        bool inZone = DistanceTo(Current) <= _tuning.zoneRadius;
        bool slow = truck.Velocity.magnitude < _tuning.slowSpeed;
        TooFast = inZone && !slow;
        WaitingForPizza = false;
        if (!inZone || !slow) return;

        if (!_kitchen.TryDeliverFromRack(out int order))
        {
            WaitingForPizza = true;
            return;
        }
        Delivered++;
        _kitchen.Say(_kitchen.Orders.Orders[order].Recipe.name + " delivered!", true);
        if (Delivered >= _tuning.deliveries)
        {
            OnDelivered?.Invoke(Delivered, 0f);
            End(RunState.Finished);
            return;
        }
        float bonus = _allowances[Delivered];
        _timeLeft += bonus;
        PlaceBeacon();
        OnDelivered?.Invoke(Delivered, bonus);
    }

    private void End(RunState result)
    {
        State = result;
        WaitingForPizza = false;
        TooFast = false;
        _city.Truck.ControlLocked = true;
        if (result == RunState.Finished && _beacon != null) _beacon.gameObject.SetActive(false);
        RaiseEnded(result);
    }

    private void PlaceBeacon()
    {
        Vector2 spot = SpotAt(Delivered);
        _beacon.position = new Vector3(spot.x, 0f, spot.y);
    }

    private float Allowance(float straightDistance) =>
        straightDistance * _tuning.pathFactor / _tuning.averageSpeed + _tuning.marginSeconds;

    // Seeded spots on the centre lines of the streets, each far enough from the one before it
    private void PickSpots()
    {
        CityLayout layout = _city.Layout;
        CityTuning city = _city.CityTuning;
        RouteRandom rng = new RouteRandom(_tuning.seed);
        Vector2 previous = layout.Start;
        const int triesPerSpot = 60;
        for (int n = 0; n < _tuning.deliveries; n++)
        {
            Vector2 best = previous;
            float bestDistance = -1f;
            for (int attempt = 0; attempt < triesPerSpot; attempt++)
            {
                bool alongZ = rng.Next() < 0.5f;   // a street running along z has a fixed x
                int street = rng.Index((alongZ ? city.blocksX : city.blocksZ) + 1);
                float length = alongZ ? city.SizeZ : city.SizeX;
                float along = rng.Range(_tuning.endClearance, length - _tuning.endClearance);
                float across = layout.StreetCenter(street);
                Vector2 spot = alongZ ? new Vector2(across, along) : new Vector2(along, across);
                float distance = Vector2.Distance(previous, spot);
                if (distance > bestDistance)
                {
                    best = spot;
                    bestDistance = distance;
                }
                if (distance >= _tuning.minLegDistance) break;
            }
            _spots.Add(best);
            previous = best;
        }
    }
}
