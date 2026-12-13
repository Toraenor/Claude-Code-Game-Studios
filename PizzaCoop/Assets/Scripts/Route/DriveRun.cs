using UnityEngine;

/// <summary>
/// A run the game scene starts and ends: the route's run (<see cref="RouteRun"/>) or the city's free roam
/// (<see cref="CityRun"/>). <see cref="GameRun"/> holds it until the countdown ends and listens for its end. Story-007.
/// </summary>
public abstract class DriveRun : MonoBehaviour
{
    /// <summary>Raised once when the run ends, with how it ended (never Running).</summary>
    public event System.Action<RunState> OnRunEnded;

    /// <summary>While true the traffic holds still (the join screen and the start countdown).</summary>
    public abstract bool TrafficPaused { get; set; }

    /// <summary>Tells listeners the run ended.</summary>
    protected void RaiseEnded(RunState result) => OnRunEnded?.Invoke(result);
}
