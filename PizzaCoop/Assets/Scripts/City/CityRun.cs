using UnityEngine;

/// <summary>
/// The city's run (story-007): free roam, so it never ends. It only lets <see cref="GameRun"/> hold the traffic
/// until the countdown is over. The destination, timer and win/lose come with story 008.
/// </summary>
public class CityRun : DriveRun
{
    [SerializeField] private CityBuilder _city;

    /// <inheritdoc/>
    public override bool TrafficPaused
    {
        get => _city != null && _city.TrafficPaused;
        set { if (_city != null) _city.TrafficPaused = value; }
    }

    private void Awake()
    {
        if (_city == null)
        {
            Debug.LogError("CityRun: _city is not assigned. Use the City prefab (Assets/Prefabs/City.prefab).", this);
            enabled = false;
        }
    }
}
