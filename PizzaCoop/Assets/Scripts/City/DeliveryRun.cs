using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The city's delivery shift. Implements stories 008 and 018 (design/game-brief.md, Goal and fail state). Several customers
/// wait at once, one per open order (one per row of the board), each at a stop on the city's streets shown by a beacon in
/// their colour. The driver chooses whom to serve: entering a customer's zone slowly hands over a box of their pizza from the
/// rack. A delivery scores more points the less the customer waited; a customer who waits <see cref="DeliveryTuning.patienceSeconds"/>
/// leaves, and the lost order costs points. Each delivery or loss brings a new customer with a new order elsewhere.
/// A fixed clock: when it reaches 0 the shift is won with at least one star and lost with none.
/// <see cref="GameRun"/> holds it (disabled) until the countdown ends, and shows the end screen when it ends.
/// When the shift ends the truck is locked: it brakes to a stop and ignores the driver.
/// Story 034: boxes cool, and a cold pizza earns fewer points; with <see cref="DeliveryTuning.rivalsOn"/> a rival gang
/// (<see cref="RivalGang"/>) steals orders and rams a parked truck.
/// </summary>
[DefaultExecutionOrder(50)]   // after CityBuilder, which makes the layout in its Awake, and after Kitchen, which opens the orders
public class DeliveryRun : DriveRun
{
    [SerializeField] private DeliveryTuning _tuning;
    [Tooltip("The tall marker shown at each waiting customer's stop (Assets/Prefabs/Beacon.prefab), tinted in their colour. May have a 'Zone' child, scaled to the zone.")]
    [SerializeField] private GameObject _beaconPrefab;
    [Tooltip("The customer who waits at a stop (Assets/Prefabs/Customer.prefab, story-012). A few are spawned and reused. Optional: without it the stops have no customer.")]
    [SerializeField] private Customer _customerPrefab;
    [Tooltip("Customers spawned for the shift: the waiting ones, plus room for those still cheering or walking off. Should they all be busy, one more is spawned.")]
    [Min(1)] [SerializeField] private int _customerPool = 6;
    [Tooltip("Scene link: the city the stops lie in.")]
    [SerializeField] private CityBuilder _city;
    [Tooltip("Scene link: the kitchen whose rack the pizzas are delivered from.")]
    [SerializeField] private Kitchen _kitchen;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    // One waiting customer: their order (an index into the kitchen's orders), where they stand, how long they still wait
    private class Stop
    {
        public int Order;
        public Vector2 Spot;
        public float WaitLeft;
        public Customer Customer;
        public Transform Beacon;
        public Renderer[] Renderers;
        public bool Placed;
    }

    private Stop[] _stops = new Stop[0];
    private readonly List<Customer> _customers = new List<Customer>();
    private RouteRandom _rng;
    private int _customerNumber;
    private bool _prepared;
    private bool _started;
    private bool _errorLogged;
    private float _timeLeft;
    private RivalGang _gang;

    /// <summary>Raised after a delivery with the customer's slot (0 = A) and the points it earned.</summary>
    public event System.Action<int, int> OnDelivered;

    /// <summary>Raised when a customer gives up, with their slot and the points it cost.</summary>
    public event System.Action<int, int> OnOrderLost;

    /// <summary>Raised after <see cref="OnDelivered"/> when that delivery earned a star, with how many stars the shift has now.</summary>
    public event System.Action<int> OnStarEarned;

    /// <summary>Raised when a rival thief sets off, with the slot of the customer it is after (story 034).</summary>
    public event System.Action<int> OnThiefSent;

    /// <summary>Raised when a rival van sets off to ram the parked truck (story 034).</summary>
    public event System.Action OnRammerSent;

    /// <summary>How cold the pizza of the last delivery was: 0 hot, 1 cold (story 034). Read it in <see cref="OnDelivered"/>.</summary>
    public float LastDeliveryCold { get; private set; }

    /// <summary>True when the last lost order was stolen by a rival rather than given up on (story 034). Read it in <see cref="OnOrderLost"/>.</summary>
    public bool LastLossStolen { get; private set; }

    /// <summary>The rival gang, or null when it is off or the shift has not started (story 034).</summary>
    public RivalGang Gang => _gang;

    /// <summary>The slot of the customer a rival thief is after, or -1.</summary>
    public int ThiefTarget => _gang != null ? _gang.ThiefSlot : -1;

    /// <summary>Driving (the clock counts down), ended with a star (<see cref="RunState.Finished"/>) or without (<see cref="RunState.TimedOut"/>).</summary>
    public RunState State { get; private set; } = RunState.Running;

    /// <summary>Deliveries made so far.</summary>
    public int Delivered { get; private set; }

    /// <summary>Orders lost so far.</summary>
    public int Lost { get; private set; }

    /// <summary>Points scored so far.</summary>
    public int Score { get; private set; }

    /// <summary>Stars the score gives now. A lost order can take one back.</summary>
    public int Stars => RunStats.StarsFor(Score, _tuning.starPoints);

    /// <summary>Seconds left on the clock (never below 0).</summary>
    public float TimeLeft
    {
        get
        {
            Prepare();
            return _timeLeft;
        }
    }

    /// <summary>The slot of the customer whose zone the truck is in, or -1.</summary>
    public int ZoneSlot { get; private set; } = -1;

    /// <summary>True while the truck is in a customer's zone, slow enough, and the rack is empty.</summary>
    public bool WaitingForPizza { get; private set; }

    /// <summary>True while the truck is in a customer's zone, slow enough, and the rack holds only other pizzas.</summary>
    public bool WrongPizza { get; private set; }

    /// <summary>True while the truck is in a customer's zone but going too fast to deliver.</summary>
    public bool TooFast { get; private set; }

    /// <summary>The truck being driven.</summary>
    public TruckController Truck => _city.Truck;

    /// <summary>The kitchen the pizzas come from.</summary>
    public Kitchen Kitchen => _kitchen;

    /// <summary>The delivery values.</summary>
    public DeliveryTuning Tuning => _tuning;

    /// <summary>True once the shift could be set up, so there are customers.</summary>
    public bool HasDestinations
    {
        get
        {
            Prepare();
            return _prepared;
        }
    }

    /// <summary>How many customers wait at once (one per open order).</summary>
    public int CustomerCount
    {
        get
        {
            Prepare();
            return _stops.Length;
        }
    }

    /// <summary>Where customer <paramref name="slot"/> waits, on the ground (x, z in world metres).</summary>
    public Vector2 SpotOf(int slot) => _stops[slot].Spot;

    /// <summary>Seconds customer <paramref name="slot"/> still waits before their order is lost.</summary>
    public float WaitLeft(int slot) => _stops[slot].WaitLeft;

    /// <summary>The order of customer <paramref name="slot"/>: an index into the kitchen's orders.</summary>
    public int OrderOf(int slot) => _stops[slot].Order;

    /// <summary>How cold the box customer <paramref name="slot"/> would get is: 0 hot, 1 cold, 0 when there is none.</summary>
    public float ColdShareFor(int slot) => _kitchen.ColdShareFor(_kitchen.Orders.Orders[_stops[slot].Order].Recipe);

    /// <summary>True when a box of customer <paramref name="slot"/>'s pizza stands in the rack.</summary>
    public bool IsReady(int slot) => _kitchen.RackHolds(_kitchen.Orders.Orders[_stops[slot].Order].Recipe);

    /// <summary>The customer standing at slot <paramref name="slot"/>'s stop, or null without customers.</summary>
    public Customer CustomerAt(int slot) => _stops[slot].Customer;

    /// <summary>Straight-line distance in metres from the truck to a point on the ground.</summary>
    public float DistanceTo(Vector2 spot) => Vector2.Distance(TruckSpot, spot);

    private Vector2 TruckSpot => new Vector2(_city.Truck.Position.x, _city.Truck.Position.z);

    /// <inheritdoc/>
    public override bool TrafficPaused
    {
        get => _city != null && _city.TrafficPaused;
        set { if (_city != null) _city.TrafficPaused = value; }
    }

    /// <summary>
    /// Runs the shift with these values instead of the prefab's (story 019, called by <see cref="ShiftLoader"/> before
    /// Awake): its length, star numbers, customer seed, points, cooling and gang. Null keeps the prefab's.
    /// </summary>
    public void UseShift(DeliveryTuning tuning)
    {
        if (tuning == null) return;
        if (_prepared) Debug.LogWarning("DeliveryRun: the shift's values came after the run was prepared; they are ignored.", this);
        else _tuning = tuning;
    }

    private void Awake()
    {
        Prepare();
    }


    // Starts the clock's count, opens a stop per open order and shows its beacon. Safe to call again.
    // Called by Awake and by anything that asks early, because GameRun keeps this component disabled until the countdown ends.
    private void Prepare()
    {
        if (_prepared) return;
        if (_tuning == null || _beaconPrefab == null || _city == null || _kitchen == null || _city.Layout == null || _city.Truck == null || _kitchen.Orders == null)
        {
            if (!_errorLogged)
                Debug.LogError("DeliveryRun: the tuning, the beacon prefab, the city (with its layout and truck) or the kitchen (with its orders) is not assigned. Use the DeliveryRun prefab (Assets/Prefabs/DeliveryRun.prefab) and link the city and the kitchen in the scene.", this);
            _errorLogged = true;
            enabled = false;
            return;
        }
        _prepared = true;

        _rng = new RouteRandom(_tuning.seed);
        _timeLeft = _tuning.shiftSeconds;
        SpawnCustomers();
        _stops = new Stop[_kitchen.Orders.Open.Count];
        for (int slot = 0; slot < _stops.Length; slot++)
        {
            Stop stop = _stops[slot] = new Stop();
            stop.Beacon = Instantiate(_beaconPrefab, Vector3.zero, Quaternion.identity).transform;
            stop.Beacon.name = "Beacon " + _tuning.LetterOf(slot);
            Transform zone = stop.Beacon.Find("Zone");
            if (zone != null) zone.localScale = new Vector3(_tuning.zoneRadius * 2f, zone.localScale.y, _tuning.zoneRadius * 2f);
            stop.Renderers = stop.Beacon.GetComponentsInChildren<Renderer>();
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, _tuning.ColorOf(slot));
            foreach (Renderer r in stop.Renderers) r.SetPropertyBlock(block);
            NewCustomer(slot, _city.Layout.Start);
        }
    }

    // Customers (story-012) are spawned once and reused; they read this run, so nothing else here depends on them
    private void SpawnCustomers()
    {
        if (_customerPrefab == null)
        {
            Debug.LogWarning("DeliveryRun: no customer prefab assigned (Assets/Prefabs/Customer.prefab); the stops have no customer.", this);
            return;
        }
        for (int i = 0; i < _customerPool; i++) SpawnCustomer();
    }

    private Customer SpawnCustomer()
    {
        Customer customer = Instantiate(_customerPrefab, Vector3.zero, Quaternion.identity);
        customer.Bind(this, _city);
        _customers.Add(customer);
        return customer;
    }

    // The slot's open order gets a customer at a new stop, far from where the truck is, with a full wait
    private void NewCustomer(int slot, Vector2 from)
    {
        Stop stop = _stops[slot];
        stop.Order = _kitchen.Orders.Open[slot];
        stop.Spot = PickSpot(from, slot);
        stop.WaitLeft = _tuning.patienceSeconds;
        stop.Beacon.position = new Vector3(stop.Spot.x, 0f, stop.Spot.y);
        stop.Placed = true;
        stop.Customer = _customers.Find(c => c.Free);
        if (stop.Customer == null && _customerPrefab != null) stop.Customer = SpawnCustomer();   // every one is still busy: rare
        if (stop.Customer != null) stop.Customer.GoTo(_customerNumber, stop.Spot, slot);
        _customerNumber++;
    }

    private void FixedUpdate()
    {
        if (State != RunState.Running) return;
        if (!_started)
        {
            // GameRun enables the run when the countdown ends: the clock and the first customers' waits start full from then
            _started = true;
            _timeLeft = _tuning.shiftSeconds;
            foreach (Stop stop in _stops) stop.WaitLeft = _tuning.patienceSeconds;
            _kitchen.SetCooling(_tuning.hotSeconds, _tuning.coolingSeconds);   // boxes cool from the start of the shift, not the countdown
            if (_tuning.rivalsOn)
            {
                _gang = new RivalGang(_tuning, _city);
                _gang.OnThiefSent += slot => OnThiefSent?.Invoke(slot);
                _gang.OnRammerSent += () => OnRammerSent?.Invoke();
            }
        }
        float dt = Time.fixedDeltaTime;
        _timeLeft -= dt;
        foreach (Stop stop in _stops) stop.WaitLeft -= dt;
        // The delivery is checked first: reaching a zone on the last step of the shift or of a wait still counts
        CheckZones();
        for (int slot = 0; slot < _stops.Length; slot++)
            if (_stops[slot].WaitLeft <= 0f) LoseOrder(slot, false);
        if (_gang != null)
        {
            int stolen = _gang.Step(dt, _tuning.shiftSeconds - _timeLeft, this);
            if (stolen >= 0) LoseOrder(stolen, true);
        }
        if (_timeLeft <= 0f)
        {
            _timeLeft = 0f;
            End(Stars > 0 ? RunState.Finished : RunState.TimedOut);
        }
    }

    // In a customer's zone and slow enough: their pizza leaves the rack, or the HUD is told why not
    private void CheckZones()
    {
        ZoneSlot = -1;
        TooFast = WaitingForPizza = WrongPizza = false;
        float nearest = _tuning.zoneRadius;
        for (int slot = 0; slot < _stops.Length; slot++)
        {
            float distance = DistanceTo(_stops[slot].Spot);
            if (distance > nearest) continue;
            nearest = distance;
            ZoneSlot = slot;
        }
        if (ZoneSlot < 0) return;
        if (_city.Truck.Velocity.magnitude >= _tuning.slowSpeed)
        {
            TooFast = true;
            return;
        }
        switch (_kitchen.TryDeliver(_stops[ZoneSlot].Order, out float cold))
        {
            case HandOver.EmptyRack: WaitingForPizza = true; break;
            case HandOver.WrongPizza: WrongPizza = true; break;
            case HandOver.Delivered: Deliver(ZoneSlot, cold); break;
        }
    }

    private void Deliver(int slot, float cold)
    {
        Stop stop = _stops[slot];
        int points = RunStats.DeliveryPoints(stop.WaitLeft, _tuning.patienceSeconds, _tuning.minPoints, _tuning.maxPoints, _tuning.pointStep, cold, _tuning.coldLoss);
        LastDeliveryCold = cold;
        int starsBefore = Stars;
        Score += points;
        Delivered++;
        ZoneSlot = -1;
        _kitchen.Say(_kitchen.Orders.Orders[stop.Order].Recipe.name + " delivered!", true);
        if (stop.Customer != null) stop.Customer.Serve();
        NewCustomer(slot, TruckSpot);
        OnDelivered?.Invoke(slot, points);
        if (Stars > starsBefore) OnStarEarned?.Invoke(Stars);
    }

    // Given up on (the wait ran out) or stolen by a rival thief: the same loss, told apart for the HUD
    private void LoseOrder(int slot, bool stolen)
    {
        LastLossStolen = stolen;
        Stop stop = _stops[slot];
        int before = Score;
        Score = RunStats.AfterLostOrder(Score, _tuning.lostOrderPoints);
        Lost++;
        _kitchen.Orders.Lose(stop.Order);
        _kitchen.SyncBoxes();
        if (stop.Customer != null) stop.Customer.GiveUp();
        NewCustomer(slot, TruckSpot);
        OnOrderLost?.Invoke(slot, before - Score);
    }

    private void End(RunState result)
    {
        State = result;
        ZoneSlot = -1;
        WaitingForPizza = WrongPizza = TooFast = false;
        _city.Truck.ControlLocked = true;
        _gang?.Clear();
        RaiseEnded(result);
    }

    // A beacon blinks while its customer's wait is nearly over (steady with reduced effects, and once the shift is over)
    private void Update()
    {
        foreach (Stop stop in _stops)
        {
            bool blink = State == RunState.Running && stop.WaitLeft <= _tuning.blinkSeconds && !GameSettings.ReduceEffects;
            bool shown = !blink || Mathf.Repeat(Time.time, 0.5f) < 0.3f;
            foreach (Renderer r in stop.Renderers) r.enabled = shown;
        }
    }

    // A seeded spot on the centre line of a street, at least minLegDistance from `from` and minCustomerGap from the other
    // waiting customers; the best try when none is
    private Vector2 PickSpot(Vector2 from, int slot)
    {
        CityLayout layout = _city.Layout;
        CityTuning city = _city.CityTuning;
        const int triesPerSpot = 60;
        Vector2 best = from;
        float bestFit = float.NegativeInfinity;
        for (int attempt = 0; attempt < triesPerSpot; attempt++)
        {
            bool alongZ = _rng.Next() < 0.5f;   // a street running along z has a fixed x
            int street = _rng.Index((alongZ ? city.blocksX : city.blocksZ) + 1);
            float length = alongZ ? city.SizeZ : city.SizeX;
            float along = _rng.Range(_tuning.endClearance, length - _tuning.endClearance);
            float across = layout.StreetCenter(street);
            Vector2 spot = alongZ ? new Vector2(across, along) : new Vector2(along, across);
            // How well it fits: the worst of the two distances, each as a share of what it must be
            float fit = Vector2.Distance(from, spot) / Mathf.Max(1f, _tuning.minLegDistance);
            for (int other = 0; other < _stops.Length; other++)
                if (other != slot && _stops[other] != null && _stops[other].Placed)
                    fit = Mathf.Min(fit, Vector2.Distance(_stops[other].Spot, spot) / Mathf.Max(1f, _tuning.minCustomerGap));
            if (fit > bestFit)
            {
                best = spot;
                bestFit = fit;
            }
            if (fit >= 1f) break;
        }
        return best;
    }
}
