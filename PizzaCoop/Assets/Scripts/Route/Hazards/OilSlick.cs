using UnityEngine;

/// <summary>
/// An oil slick: while the truck is on it grip and steering drop, and the first touch adds a spin.
/// Story-002.
/// </summary>
public class OilSlick : Hazard
{
    private bool _hit;

    /// <inheritdoc/>
    protected override void OnPlaced(RouteBuilder route) => _hit = false;

    /// <inheritdoc/>
    public override void Interact(RouteBuilder route, TruckController truck, float dt)
    {
        RouteTuning t = route.Tuning;
        float dx = truck.Position.x - transform.position.x;
        float dd = route.TruckS - S;
        if (Mathf.Abs(dd) >= t.oilHalfLength || Mathf.Abs(dx) >= t.oilHalfWidth) return;

        if (!_hit)
        {
            _hit = true;
            float direction = route.Roll() < 0.5f ? -1f : 1f;
            truck.AddSpin(direction * t.oilSpin * (t.oilSpinBase + (1f - t.oilSpinBase) * route.SpeedFraction));
        }
        truck.SetOil(t.oilSeconds);
    }
}
