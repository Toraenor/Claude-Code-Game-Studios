using UnityEngine;

/// <summary>How the run stands.</summary>
public enum RunState
{
    /// <summary>Driving; the deadline is counting down.</summary>
    Running,
    /// <summary>The truck crossed the finish line before the deadline.</summary>
    Finished,
    /// <summary>The deadline reached 0 before the finish: the run is lost.</summary>
    TimedOut,
}

/// <summary>
/// The run: counts the deadline down on the fixed step, watches for the finish line and ends the run.
/// Implements story-002 (design/game-brief.md, Goal and fail state: the deadline). The win check
/// (all orders boxed) belongs to story 005, which listens to <see cref="OnRunEnded"/>.
/// When the run ends the truck is locked: it brakes to a stop and ignores the driver.
/// </summary>
public class RouteRun : MonoBehaviour
{
    [SerializeField] private RouteBuilder _route;

    /// <summary>Whether the run is going on, finished or timed out.</summary>
    public RunState State { get; private set; } = RunState.Running;

    /// <summary>Seconds since the run began.</summary>
    public float Elapsed { get; private set; }

    /// <summary>The route being run.</summary>
    public RouteBuilder Route => _route;

    /// <summary>Seconds left until the deadline (never below 0).</summary>
    public float TimeLeft => Mathf.Max(0f, _route.Tuning.deadline - Elapsed);

    /// <summary>Raised once when the run ends, with how it ended (never Running).</summary>
    public event System.Action<RunState> OnRunEnded;

    private void Awake()
    {
        if (_route == null)
        {
            Debug.LogError("RouteRun: _route is not assigned. Use the Route prefab (Assets/Prefabs/Route.prefab).", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (State != RunState.Running) return;
        Elapsed += Time.fixedDeltaTime;
        // The finish is checked first: crossing it on the last step still counts
        if (_route.Truck.Position.z >= _route.Tuning.routeLength) End(RunState.Finished);
        else if (Elapsed >= _route.Tuning.deadline) End(RunState.TimedOut);
    }

    private void End(RunState result)
    {
        State = result;
        _route.Truck.ControlLocked = true;
        OnRunEnded?.Invoke(result);
    }
}
