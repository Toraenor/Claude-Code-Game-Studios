using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Rush meter (0..1): filled by drifting, near misses (cars and hazards passed close without contact) and clean
/// landings, emptied in part by a crash, spent by the truck on the oven-turbo boost.
/// Implements story-009 (design/game-brief.md, MVP feature 2). Sits on the Truck prefab next to
/// <see cref="TruckController"/>; the HUD reads <see cref="Level"/>. Values come from <see cref="HandlingTuning"/>.
/// </summary>
[RequireComponent(typeof(TruckController))]
public class RushMeter : MonoBehaviour
{
    [Tooltip("Handling tuning: fills, drains, near-miss distances. Assets/Data/HandlingTuning.asset.")]
    [SerializeField] private HandlingTuning _handling;

    // What is known about one thing the truck is passing
    private struct Pass
    {
        public float MinGap;
        public float MaxClosing;
        public bool Touched;
    }

    private TruckController _truck;
    private static readonly List<Component> Targets = new List<Component>();
    private static System.Action<Component> _released;
    private readonly Dictionary<Component, Pass> _passing = new Dictionary<Component, Pass>();
    private readonly List<Component> _finished = new List<Component>();

    // Fast Enter Play Mode keeps statics between runs
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Targets.Clear();
        _released = null;
    }

    /// <summary>Called by a traffic car or a hazard when it becomes active: it can then be passed for a near miss. Other hazards are ignored.</summary>
    public static void Register(Component target)
    {
        if (target is TrafficCar || target is Cone || target is Pothole) Targets.Add(target);
    }

    /// <summary>Called by a traffic car or a hazard when it is deactivated (released to its pool) or destroyed: any pass in progress is dropped.</summary>
    public static void Unregister(Component target)
    {
        Targets.Remove(target);
        _released?.Invoke(target);
    }

    /// <summary>How full the meter is, 0..1.</summary>
    public float Level { get; private set; }

    /// <summary>True when the story-009 extras are on (false in the Calm profile): the meter then stays empty and the HUD hides it.</summary>
    public bool Enabled => _handling != null && _handling.Extras;

    /// <summary>The level at which a boost can start.</summary>
    public float BoostMinLevel => _handling.boostMinLevel;

    /// <summary>True when the meter holds enough to start the boost.</summary>
    public bool CanBoost => Enabled && Level >= _handling.boostMinLevel;

    /// <summary>Adds to the meter (clamped to 0..1). Ignored in the Calm profile.</summary>
    public void Add(float amount)
    {
        if (Enabled) Level = Mathf.Clamp01(Level + amount);
    }

    /// <summary>Spends this much of the meter; returns false once it is empty.</summary>
    public bool Spend(float amount)
    {
        Level = Mathf.Max(0f, Level - amount);
        return Level > 0f;
    }

    private void Awake()
    {
        _truck = GetComponent<TruckController>();
        if (_handling == null)
        {
            Debug.LogError("RushMeter: HandlingTuning is not assigned. Use the Truck prefab (Assets/Prefabs/Truck.prefab).", this);
            enabled = false;
            return;
        }
        Level = Enabled ? _handling.startLevel : 0f;
    }

    private void OnEnable()
    {
        _truck.OnStepped += OnStepped;
        _truck.OnHit += OnHit;
        _truck.OnLanded += OnLanded;
        _truck.OnReset += _passing.Clear;
        _released += DropPass;
    }

    private void OnDisable()
    {
        _truck.OnStepped -= OnStepped;
        _truck.OnHit -= OnHit;
        _truck.OnLanded -= OnLanded;
        _truck.OnReset -= _passing.Clear;
        _released -= DropPass;
    }

    private void DropPass(Component target) => _passing.Remove(target);

    private void OnHit(TruckHit hit)
    {
        if (hit.IsCrash) Level = Mathf.Max(0f, Level - Mathf.Lerp(_handling.crashDrainMin, _handling.crashDrainMax, hit.Severity));
    }

    private void OnLanded(LandingKind kind)
    {
        if (kind == LandingKind.Clean) Add(_handling.cleanLandingFill);
    }

    private void OnStepped(float dt)
    {
        if (!Enabled) return;
        HandlingTuning h = _handling;
        if (_truck.IsDrifting) Add(h.driftFillPerSecond * dt * Mathf.Clamp01(Mathf.Abs(_truck.SlipAngle) / h.handbrakeAngle));

        TrackPasses();
    }

    // A near miss is a pass that came within the near-miss distance, never touched, at speed
    private void TrackPasses()
    {
        HandlingTuning h = _handling;
        Vector3 truckVelocity = _truck.Velocity;
        float cos = Mathf.Abs(Mathf.Cos(_truck.Heading)), sin = Mathf.Abs(Mathf.Sin(_truck.Heading));
        Vector2 half = new Vector2(h.nearMissTruckSize.x * cos + h.nearMissTruckSize.y * sin, h.nearMissTruckSize.x * sin + h.nearMissTruckSize.y * cos) / 2f;
        Vector2 centre = new Vector2(_truck.Position.x + Mathf.Sin(_truck.Heading) * h.nearMissTruckCenterZ,
                                     _truck.Position.z + Mathf.Cos(_truck.Heading) * h.nearMissTruckCenterZ);

        foreach (Component target in Targets)
        {
            Vector2 position, otherHalf, velocity;
            if (target is TrafficCar car)
            {
                position = car.WorldPosition;
                otherHalf = car.HitBox / 2f;
                velocity = car.WorldVelocity;
            }
            else
            {
                position = ((Hazard)target).Origin;
                otherHalf = Vector2.one * h.nearMissHazardRadius;
                velocity = Vector2.zero;
            }

            Vector2 gaps = new Vector2(Mathf.Abs(position.x - centre.x) - half.x - otherHalf.x, Mathf.Abs(position.y - centre.y) - half.y - otherHalf.y);
            float gap = new Vector2(Mathf.Max(0f, gaps.x), Mathf.Max(0f, gaps.y)).magnitude;
            _passing.TryGetValue(target, out Pass pass);
            if (gap <= h.nearMissDistance)
            {
                if (!_passing.ContainsKey(target)) pass.MinGap = float.MaxValue;
                pass.MinGap = Mathf.Min(pass.MinGap, gap);
                pass.MaxClosing = Mathf.Max(pass.MaxClosing, (new Vector2(truckVelocity.x, truckVelocity.z) - velocity).magnitude);
                pass.Touched |= gap <= h.nearMissContactGap;
                _passing[target] = pass;
            }
            else if (_passing.ContainsKey(target))
            {
                if (!pass.Touched && pass.MaxClosing >= h.nearMissMinSpeed) Add(h.nearMissFill);
                _finished.Add(target);
            }
        }
        foreach (Component done in _finished) _passing.Remove(done);
        _finished.Clear();
    }
}
