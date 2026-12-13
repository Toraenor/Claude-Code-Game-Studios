using UnityEngine;

/// <summary>
/// A traffic cone: hit once, it is knocked away, spins off and slows the truck a little.
/// Story-002.
/// </summary>
public class Cone : Hazard
{
    [Tooltip("Child that tumbles when the cone is knocked.")]
    [SerializeField] private Transform _visual;

    private bool _hit;
    private Vector3 _basePosition;
    private Vector3 _offset;
    private Vector3 _velocity;
    private float _spin;

    private void Awake()
    {
        if (_visual == null)
        {
            Debug.LogError("Cone: _visual is not assigned. Use the Cone prefab (Assets/Prefabs/Cone.prefab).", this);
            enabled = false;
        }
    }

    /// <inheritdoc/>
    protected override void OnPlaced(IDriveWorld world)
    {
        _hit = false;
        _basePosition = transform.position;
        _offset = Vector3.zero;
        _velocity = Vector3.zero;
        _spin = 0f;
        if (_visual != null) _visual.localRotation = Quaternion.identity;
    }

    /// <inheritdoc/>
    public override void Tick(IDriveWorld world, float dt)
    {
        if (!_hit || _visual == null) return;
        RouteTuning t = world.Tuning;
        bool inAir = _offset.y > 0f || _velocity.y > 0f;
        _velocity.y -= t.coneGravity * dt;
        _offset += _velocity * dt;
        if (_offset.y <= 0f)
        {
            _offset.y = 0f;
            _velocity.y = 0f;
            float slide = Mathf.Exp(-t.coneGroundFriction * dt);
            _velocity.x *= slide;
            _velocity.z *= slide;
        }
        _spin += t.coneSpin * dt * (inAir ? 1f : t.coneGroundSpinFactor);
        transform.position = _basePosition + _offset;
        _visual.localRotation = Quaternion.Euler(_spin * Mathf.Rad2Deg, 0f, 0f);
    }

    /// <inheritdoc/>
    public override void Interact(IDriveWorld world, TruckController truck, float dt)
    {
        RouteTuning t = world.Tuning;
        if (_hit) return;
        float dx = Across(new Vector2(truck.Position.x, truck.Position.z));
        float dd = Along(world.TruckCenter);
        if (Mathf.Abs(dd) >= t.truckLength / 2f + t.coneMargin || Mathf.Abs(dx) >= t.truckWidth / 2f + t.coneMargin) return;

        _hit = true;
        float speed = Mathf.Abs(truck.ForwardSpeed);
        // Launched sideways and forward in the hazard's frame, turned to the world
        float side = (dx < 0f ? 1f : -1f) * (t.coneKnockSide + speed * t.coneKnockSideFactor);
        float forward = speed * t.coneKnockForwardFactor;
        Vector2 launch = Right * side + Direction * forward;
        _velocity = new Vector3(launch.x, t.coneKnockUp + speed * t.coneKnockUpFactor, launch.y);
        truck.SetLocalVelocity(truck.ForwardSpeed * t.coneSpeedKept, truck.LateralSpeed);
        truck.Kick(t.coneKick * (t.coneKickBase + world.SpeedFraction));
    }
}
