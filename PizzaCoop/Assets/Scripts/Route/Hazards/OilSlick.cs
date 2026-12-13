using UnityEngine;

/// <summary>
/// An oil slick: while the truck is on it grip and steering drop, and the first touch adds a spin.
/// Story-002.
/// </summary>
public class OilSlick : Hazard
{
    private bool _hit;

    /// <inheritdoc/>
    protected override void OnPlaced(IDriveWorld world) => _hit = false;

    /// <inheritdoc/>
    public override void Interact(IDriveWorld world, TruckController truck, float dt)
    {
        RouteTuning t = world.Tuning;
        float dx = Across(new Vector2(truck.Position.x, truck.Position.z));
        float dd = Along(world.TruckCenter);
        if (Mathf.Abs(dd) >= t.oilHalfLength || Mathf.Abs(dx) >= t.oilHalfWidth) return;

        if (!_hit)
        {
            _hit = true;
            float direction = world.Roll() < 0.5f ? -1f : 1f;
            truck.AddSpin(direction * t.oilSpin * (t.oilSpinBase + (1f - t.oilSpinBase) * world.SpeedFraction));
        }
        truck.SetOil(t.oilSeconds);
    }
}
