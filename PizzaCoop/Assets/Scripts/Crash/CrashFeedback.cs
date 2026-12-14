using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hit-stop and debris for a crash on the truck. Implements story-006 (design/game-brief.md, MVP feature 4).
/// Listens to <see cref="TruckController.OnHit"/>. The hit-stop dips Time.timeScale for a few real-time
/// hundredths of a second; the fixed step keeps its length, so every simulation stays consistent.
/// Time.timeScale is global, so one shared owner (<see cref="HitStop"/>) holds the saved scale and the end time
/// for every truck; the scale is restored once, and also when the last feedback component goes away mid-stop.
/// The debris is a particle system prefab, reused from a small pool.
/// </summary>
[RequireComponent(typeof(TruckController))]
public class CrashFeedback : MonoBehaviour
{
    [Tooltip("Crash tuning (Assets/Data/CrashTuning.asset).")]
    [SerializeField] private CrashTuning _crash;
    [Tooltip("Particle system burst at the contact (Assets/Prefabs/CrashDebris.prefab).")]
    [SerializeField] private ParticleSystem _debrisPrefab;

    private TruckController _truck;
    private readonly List<ParticleSystem> _debris = new List<ParticleSystem>();
    private int _nextDebris;

    private void Awake()
    {
        _truck = GetComponent<TruckController>();
        if (_crash == null || _debrisPrefab == null)
        {
            Debug.LogError("CrashFeedback: CrashTuning or the debris prefab is not assigned. Use the Truck prefab (Assets/Prefabs/Truck.prefab).", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _truck.OnHit += OnHit;
        HitStop.Users++;
    }

    // The truck can be missing when Awake rejected the setup
    private void OnDisable()
    {
        if (_truck != null) _truck.OnHit -= OnHit;
        HitStop.Users--;
    }

    private void OnDestroy()
    {
        foreach (ParticleSystem system in _debris)
            if (system != null) Destroy(system.gameObject);
    }

    private void Update() => HitStop.Tick();

    private void OnHit(TruckHit hit)
    {
        float strength = _crash.Strength(hit.Severity);

        if (hit.Severity >= _crash.hitStopMinSeverity)
            HitStop.Request(Mathf.Lerp(_crash.hitStopMinSeconds, _crash.hitStopMaxSeconds, hit.Severity), _crash.hitStopTimeScale);

        ParticleSystem system = NextDebris();
        Vector3 away = new Vector3(hit.DeltaVelocity.x, 0f, hit.DeltaVelocity.z);
        system.transform.SetPositionAndRotation(hit.Point + Vector3.up * 0.5f,
            Quaternion.LookRotation(away.sqrMagnitude > 0f ? away.normalized : Vector3.up, Vector3.up));
        ParticleSystem.MainModule main = system.main;
        main.startSpeedMultiplier = Mathf.Lerp(_crash.debrisMinSpeed, _crash.debrisMaxSpeed, strength);
        system.Emit(Mathf.RoundToInt(Mathf.Lerp(_crash.debrisMinCount, _crash.debrisMaxCount, strength)));
    }

    private ParticleSystem NextDebris()
    {
        if (_debris.Count < _crash.debrisPoolSize)
        {
            ParticleSystem created = Instantiate(_debrisPrefab);
            _debris.Add(created);
            return created;
        }
        _nextDebris = (_nextDebris + 1) % _debris.Count;
        return _debris[_nextDebris];
    }
}

/// <summary>
/// The one owner of the hit-stop time scale, shared by every truck (split-screen has two). It saves the time
/// scale only when no stop is running, keeps the latest end time of all requests, and restores the scale exactly
/// once. Static state is reset when the subsystems load, so a play session never starts with a stale stop
/// (play mode may be entered without a domain reload).
/// </summary>
public static class HitStop
{
    private static bool _active;
    private static float _savedScale = 1f;
    private static float _endTime;

    /// <summary>Number of enabled <see cref="CrashFeedback"/> components; the stop ends when the last one goes.</summary>
    public static int Users
    {
        get => _users;
        set
        {
            _users = Mathf.Max(0, value);
            if (_users == 0) End();
        }
    }
    private static int _users;

    /// <summary>Slows time to this scale for this many real seconds, or longer if a stop is already running.</summary>
    public static void Request(float seconds, float timeScale)
    {
        if (GameSettings.ReduceEffects) return;   // art bible Section 7: no hit-stop with reduce effects
        if (Time.timeScale <= 0f && !_active) return;
        if (!_active)
        {
            _active = true;
            _savedScale = Time.timeScale;
            _endTime = 0f;
        }
        _endTime = Mathf.Max(_endTime, Time.unscaledTime + seconds);
        Time.timeScale = timeScale;
    }

    /// <summary>Ends the stop once its time is up. Call every frame.</summary>
    public static void Tick()
    {
        if (_active && Time.unscaledTime >= _endTime) End();
    }

    /// <summary>Ends a running stop at once and restores the time scale (the pause menu calls this before it freezes time).</summary>
    public static void Cancel() => End();

    private static void End()
    {
        if (!_active) return;
        _active = false;
        Time.timeScale = _savedScale;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        End();
        _users = 0;
    }
}
