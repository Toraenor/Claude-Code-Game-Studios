using UnityEngine;

/// <summary>
/// A pothole: kicks the suspension once, harder at speed, and gives the truck a little random spin.
/// Story-002; kick sizes in <see cref="RouteTuning"/>.
/// </summary>
public class Pothole : Hazard
{
    private bool _hit;

    /// <inheritdoc/>
    protected override void OnPlaced(RouteBuilder route) => _hit = false;

    /// <inheritdoc/>
    public override void Interact(RouteBuilder route, TruckController truck, float dt)
    {
        RouteTuning t = route.Tuning;
        if (_hit) return;
        float dx = truck.Position.x - transform.position.x;
        float dd = route.TruckS - S;
        if (Mathf.Abs(dd) >= t.truckLength / 2f || Mathf.Abs(dx) >= t.truckWidth / 2f + t.potholeMargin) return;

        _hit = true;
        float speedFraction = route.SpeedFraction;
        truck.Kick(t.potholeKick * (t.potholeKickBase + (1f - t.potholeKickBase) * speedFraction));
        truck.AddSpin((route.Roll() - 0.5f) * t.potholeSpin * speedFraction);
    }
}
