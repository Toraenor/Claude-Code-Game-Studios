using UnityEngine;

/// <summary>
/// A pothole: kicks the suspension once, harder at speed, and gives the truck a little random spin.
/// Story-002; kick sizes in <see cref="RouteTuning"/>.
/// </summary>
public class Pothole : Hazard
{
    private bool _hit;

    /// <inheritdoc/>
    protected override void OnPlaced(IDriveWorld world) => _hit = false;

    /// <inheritdoc/>
    public override void Interact(IDriveWorld world, TruckController truck, float dt)
    {
        RouteTuning t = world.Tuning;
        if (_hit) return;
        float dx = Across(new Vector2(truck.Position.x, truck.Position.z));
        float dd = Along(world.TruckCenter);
        if (Mathf.Abs(dd) >= t.truckLength / 2f || Mathf.Abs(dx) >= t.truckWidth / 2f + t.potholeMargin) return;

        _hit = true;
        float speedFraction = world.SpeedFraction;
        truck.Kick(t.potholeKick * (t.potholeKickBase + (1f - t.potholeKickBase) * speedFraction));
        truck.AddSpin((world.Roll() - 0.5f) * t.potholeSpin * speedFraction);
    }
}
