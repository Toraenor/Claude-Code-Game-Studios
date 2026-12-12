using UnityEngine;

/// <summary>
/// A full-width speed bump: each axle kicks the suspension as it crosses, harder at speed.
/// Story-002.
/// </summary>
public class SpeedBump : Hazard
{
    [Tooltip("Child that is stretched to the road width and the bump length.")]
    [SerializeField] private Transform _body;

    private void Awake()
    {
        if (_body == null)
        {
            Debug.LogError("SpeedBump: _body is not assigned. Use the SpeedBump prefab (Assets/Prefabs/SpeedBump.prefab).", this);
            enabled = false;
        }
    }

    /// <inheritdoc/>
    protected override void OnPlaced(RouteBuilder route)
    {
        if (_body == null) return;
        Vector3 scale = _body.localScale;
        _body.localScale = new Vector3(route.HalfWidth * 2f, scale.y, route.Tuning.speedBumpLength);
    }

    /// <inheritdoc/>
    public override void Interact(RouteBuilder route, TruckController truck, float dt)
    {
        RouteTuning t = route.Tuning;
        float kick = t.speedBumpKick * Mathf.Pow(route.SpeedFraction, t.speedBumpKickPower) + t.speedBumpKickBase;
        float axleShift0 = t.frontAxle, axleShift1 = t.rearAxle;
        if (route.PreviousTruckS + axleShift0 < S && route.TruckS + axleShift0 >= S) truck.Kick(kick);
        if (route.PreviousTruckS + axleShift1 < S && route.TruckS + axleShift1 >= S) truck.Kick(kick);
    }
}
