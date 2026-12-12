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
    protected override void OnPlaced(RouteBuilder route)
    {
        _hit = false;
        _basePosition = transform.position;
        _offset = Vector3.zero;
        _velocity = Vector3.zero;
        _spin = 0f;
        if (_visual != null) _visual.localRotation = Quaternion.identity;
    }

    /// <inheritdoc/>
    public override void Tick(RouteBuilder route, float dt)
    {
        if (!_hit || _visual == null) return;
        RouteTuning t = route.Tuning;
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
    public override void Interact(RouteBuilder route, TruckController truck, float dt)
    {
        RouteTuning t = route.Tuning;
        if (_hit) return;
        float dx = truck.Position.x - _basePosition.x;
        float dd = route.TruckS - S;
        if (Mathf.Abs(dd) >= t.truckLength / 2f + t.coneMargin || Mathf.Abs(dx) >= t.truckWidth / 2f + t.coneMargin) return;

        _hit = true;
        float speed = truck.ForwardSpeed;
        _velocity = new Vector3((dx < 0f ? 1f : -1f) * (t.coneKnockSide + speed * t.coneKnockSideFactor),
                                t.coneKnockUp + speed * t.coneKnockUpFactor,
                                speed * t.coneKnockForwardFactor);
        truck.SetLocalVelocity(speed * t.coneSpeedKept, truck.LateralSpeed);
        truck.Kick(t.coneKick * (t.coneKickBase + route.SpeedFraction));
    }
}
