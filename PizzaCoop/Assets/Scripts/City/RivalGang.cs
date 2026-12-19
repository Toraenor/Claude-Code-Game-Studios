using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The rival gang of story 034 (production/epics/pizza-rush-3d/story-034-keep-the-truck-moving.md): vans that push the driver
/// to keep moving. A thief sets off on a schedule for the order with the least time left that will still be waiting when
/// the van gets there (<see cref="PickTarget"/>), and steals it if it reaches the customer first; a rammer comes for a truck parked outside every customer's zone and drives into it. At most one
/// of each at a time. The vans are traffic cars of the city (<see cref="CityBuilder.SpawnRival"/>), so the truck can hit
/// them and they can hit it, with the city's crash code. Plain C#, owned and stepped by <see cref="DeliveryRun"/>.
/// </summary>
public class RivalGang
{
    private class Van
    {
        public TrafficCar Car;
        public CityPath Path;
        public float LeavingFor;
        public int Slot = -1;        // thief: the customer it is after
        public int Order = -1;       // thief: their order, to see it delivered or lost
        public Vector2 Spot;         // thief: where they wait
    }

    private readonly DeliveryTuning _tuning;
    private readonly CityBuilder _city;
    private readonly StreetGrid _grid;
    private RouteRandom _rng;
    private Van _thief, _rammer;
    private readonly List<Van> _leaving = new List<Van>();
    private float _nextThiefAt;
    private Vector2 _parkedAt;

    /// <summary>Raised when a thief sets off, with the slot of the customer it is after.</summary>
    public event System.Action<int> OnThiefSent;

    /// <summary>Raised when a rammer sets off for the parked truck.</summary>
    public event System.Action OnRammerSent;

    /// <summary>The thief on its way, or null.</summary>
    public TrafficCar Thief => _thief?.Car;

    /// <summary>The slot of the customer the thief is after, or -1.</summary>
    public int ThiefSlot => _thief != null ? _thief.Slot : -1;

    /// <summary>The rammer on its way, or null.</summary>
    public TrafficCar Rammer => _rammer?.Car;

    /// <summary>How long the truck has stood parked outside every customer's zone (s).</summary>
    public float ParkedFor { get; private set; }

    /// <summary>When the next thief sets off, in seconds into the shift.</summary>
    public float NextThiefAt => _nextThiefAt;

    /// <summary>Vans on the streets, on their way or leaving.</summary>
    public int VanCount => _leaving.Count + (_thief != null ? 1 : 0) + (_rammer != null ? 1 : 0);

    /// <summary>A gang in this city with these values; it sends nothing until <see cref="Step"/> is called.</summary>
    public RivalGang(DeliveryTuning tuning, CityBuilder city)
    {
        _tuning = tuning;
        _city = city;
        _grid = new StreetGrid(city.CityTuning);
        _rng = new RouteRandom(unchecked(tuning.seed * 7919 + 34));   // its own stream: the customers' stops stay as they were
        _nextThiefAt = tuning.firstRivalSeconds;
    }

    /// <summary>
    /// One fixed step, after the run has checked the customers' zones. <paramref name="elapsed"/> is the time since the
    /// shift started. Returns the slot of a customer whose order a thief has just stolen, or -1; the run loses that order.
    /// </summary>
    public int Step(float dt, float elapsed, DeliveryRun run)
    {
        int stolen = StepThief(elapsed, run);
        StepRammer(dt, run);
        StepLeaving(dt);   // last: a van that reached the end of its way this step goes now, never standing still at full speed
        return stolen;
    }

    /// <summary>Takes every van off the streets (the shift is over).</summary>
    public void Clear()
    {
        if (_thief != null) _leaving.Add(_thief);
        if (_rammer != null) _leaving.Add(_rammer);
        _thief = _rammer = null;
        foreach (Van van in _leaving) _city.RemoveCar(van.Car);
        _leaving.Clear();
    }

    private Vector2 TruckCentre => _city.TruckCenter;

    private int StepThief(float elapsed, DeliveryRun run)
    {
        if (_thief != null)
        {
            if (run.OrderOf(_thief.Slot) != _thief.Order)
            {
                Leave(ref _thief);   // delivered or lost first: it gives up
                return -1;
            }
            if (Vector2.Distance(_thief.Car.WorldPosition, _thief.Spot) <= _tuning.zoneRadius)
            {
                int slot = _thief.Slot;
                Leave(ref _thief);
                return slot;
            }
            if (_thief.Car.S >= _thief.Path.Length) Leave(ref _thief);   // knocked past the stop: it gives up
            return -1;
        }
        if (elapsed < _nextThiefAt || run.CustomerCount == 0) return -1;
        _nextThiefAt = elapsed + _rng.Range(_tuning.rivalIntervalMin, Mathf.Max(_tuning.rivalIntervalMin, _tuning.rivalIntervalMax));
        SendThief(run, PickTarget(run.CustomerCount, run.WaitLeft, _tuning.rivalStartDistance / Mathf.Max(0.01f, _tuning.rivalSpeed)));
        return -1;
    }

    /// <summary>
    /// The customer a thief goes for: of the <paramref name="count"/> waiting, the one with the least wait left that still
    /// outlasts the trip (<paramref name="tripSeconds"/>), so the gang threatens the order the pair should deliver next and
    /// never the fresh one a stolen order leaves behind. If every order runs out before the trip, the one with the most wait
    /// left. -1 when nobody waits.
    /// </summary>
    public static int PickTarget(int count, System.Func<int, float> waitLeft, float tripSeconds)
    {
        int soonest = -1, latest = -1;
        for (int slot = 0; slot < count; slot++)
        {
            float wait = waitLeft(slot);
            if (wait > tripSeconds && (soonest < 0 || wait < waitLeft(soonest))) soonest = slot;
            if (latest < 0 || wait > waitLeft(latest)) latest = slot;
        }
        return soonest >= 0 ? soonest : latest;
    }

    // A van at a crossing about rivalStartDistance away from the customer along the streets, never close to the truck
    private void SendThief(DeliveryRun run, int slot)
    {
        Vector2 spot = run.SpotOf(slot);
        float[] distance = _grid.DistancesFrom(spot);
        float wanted = _tuning.rivalStartDistance;
        List<int> good = new List<int>();
        int fallback = -1;
        for (int node = 0; node < distance.Length; node++)
        {
            if (Vector2.Distance(_grid.Node(node), TruckCentre) < _tuning.rivalSpawnClear) continue;
            if (Mathf.Abs(distance[node] - wanted) <= wanted * _tuning.rivalStartSlack) good.Add(node);
            if (fallback < 0 || Mathf.Abs(distance[node] - wanted) < Mathf.Abs(distance[fallback] - wanted)) fallback = node;
        }
        int start = good.Count > 0 ? good[_rng.Index(good.Count)] : fallback;
        if (start < 0) return;

        List<Vector2> way = _grid.Route(_grid.Node(start), spot);
        way.Add(_grid.BeyondEnd(way, _tuning.rivalDriveOnMetres));
        CityPath path = new CityPath(StreetGrid.OffsetRight(way, _city.CityTuning.laneOffset));
        _thief = new Van { Car = _city.SpawnRival(path, _tuning.rivalSpeed, _tuning.rivalColor), Path = path, Slot = slot, Order = run.OrderOf(slot), Spot = spot };
        OnThiefSent?.Invoke(slot);
    }

    private void StepRammer(float dt, DeliveryRun run)
    {
        Vector2 truck = TruckCentre;
        if (_rammer != null)
        {
            ParkedFor = 0f;
            // It has hit something (the truck, most likely), the truck has driven off, or it is through: it leaves
            if (_rammer.Car.Knocked || Vector2.Distance(truck, _parkedAt) > _tuning.rammerGiveUpDistance || _rammer.Car.S >= _rammer.Path.Length)
                Leave(ref _rammer);
            return;
        }
        bool parked = run.Truck.Velocity.magnitude < _tuning.parkedSpeed && run.ZoneSlot < 0;
        if (!parked)
        {
            ParkedFor = 0f;
            return;
        }
        if (ParkedFor <= 0f) _parkedAt = truck;
        ParkedFor += dt;
        if (ParkedFor < _tuning.parkedSeconds) return;
        ParkedFor = 0f;
        SendRammer(truck);
    }

    // A van rammerStartDistance along the truck's street, driving straight at it and on past it
    private void SendRammer(Vector2 truck)
    {
        Vector2 onStreet = _grid.Snap(truck, out bool alongZ, out _);
        Vector2 sideways = truck - onStreet;   // so it drives in line with the truck
        Vector2 ahead = _grid.MoveAlong(onStreet, alongZ, _tuning.rammerStartDistance, out bool aheadFits);
        Vector2 behind = _grid.MoveAlong(onStreet, alongZ, -_tuning.rammerStartDistance, out bool behindFits);
        Vector2 start = aheadFits && behindFits ? (_rng.Next() < 0.5f ? ahead : behind)
            : aheadFits ? ahead : behindFits ? behind
            : (ahead - onStreet).sqrMagnitude >= (behind - onStreet).sqrMagnitude ? ahead : behind;
        List<Vector2> way = new List<Vector2> { start + sideways, truck };
        way.Add(_grid.BeyondEnd(way, _tuning.rivalDriveOnMetres));
        CityPath path = new CityPath(way);
        _rammer = new Van { Car = _city.SpawnRival(path, _tuning.rammerSpeed, _tuning.rivalColor), Path = path };
        OnRammerSent?.Invoke();
    }

    private void Leave(ref Van van)
    {
        _leaving.Add(van);
        van = null;
    }

    // A van that gave up or has done its job drives on and goes at the end of its way, once far from the truck, or after a while
    private void StepLeaving(float dt)
    {
        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            Van van = _leaving[i];
            van.LeavingFor += dt;
            bool through = van.Car.S >= van.Path.Length && !van.Car.Knocked;
            bool far = Vector2.Distance(van.Car.WorldPosition, TruckCentre) > _tuning.rivalVanishDistance;
            if (!through && !far && van.LeavingFor < _tuning.rivalLeaveSeconds) continue;
            _city.RemoveCar(van.Car);
            _leaving.RemoveAt(i);
        }
    }
}
