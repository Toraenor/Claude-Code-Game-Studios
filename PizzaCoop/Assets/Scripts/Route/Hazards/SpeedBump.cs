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
    protected override void OnPlaced(IDriveWorld world)
    {
        if (_body == null) return;
        Vector3 scale = _body.localScale;
        _body.localScale = new Vector3(HalfWidth * 2f, scale.y, world.Tuning.speedBumpLength);
    }

    /// <inheritdoc/>
    public override void Interact(IDriveWorld world, TruckController truck, float dt)
    {
        RouteTuning t = world.Tuning;
        float kick = t.speedBumpKick * Mathf.Pow(world.SpeedFraction, t.speedBumpKickPower) + t.speedBumpKickBase;
        float axleShift0 = t.frontAxle, axleShift1 = t.rearAxle;
        float before = Along(world.PreviousTruckCenter), now = Along(world.TruckCenter);
        if (before + axleShift0 < 0f && now + axleShift0 >= 0f) truck.Kick(kick);
        if (before + axleShift1 < 0f && now + axleShift1 >= 0f) truck.Kick(kick);
    }
}
