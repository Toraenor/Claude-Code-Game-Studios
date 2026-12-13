using UnityEngine;

/// <summary>The three traffic models; each has its own prefab.</summary>
public enum CarKind { Sedan, Van, Tractor }

/// <summary>
/// A car driving along a lane of the route. Implements story-002 (design/game-brief.md, MVP feature 4),
/// ported from the car part of roadCollisions() in prototypes/pizza-rush-2/index.html, and the knocked state
/// of story-006.
/// The route creates it when the truck gets close, calls <see cref="Simulate"/> every truck fixed step
/// and handles its collisions. The transform is interpolated between fixed steps.
/// On its rail it is described by a distance <see cref="S"/> (the world z) and a lane <see cref="Offset"/>.
/// A hit (<see cref="Knock"/>) frees it: it slides and spins on the ground with its own velocity, then,
/// once slow enough (or after a time limit), rejoins the nearest lane and drives on. S and Offset stay valid
/// in both states, so the rest of the route treats it the same.
/// </summary>
public class TrafficCar : MonoBehaviour
{
    [SerializeField] private CarKind _kind;
    [Tooltip("Body parts painted with the car's colour.")]
    [SerializeField] private Renderer[] _tinted;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private RouteBuilder _route;
    private Material _paint;
    private float _prevS;
    private float _prevOffset;

    // Knocked state: world velocity (x, z) and yaw rate; the heading is the rail heading plus _yawOffset
    private bool _knocked;
    private Vector2 _velocity;
    private float _yawRate;
    private float _knockTime;
    private float _yawOffset;
    private float _prevYawOffset;
    private float _hop;
    private float _hopSpeed;
    private float _prevHop;

    /// <summary>Which model this prefab is.</summary>
    public CarKind Kind => _kind;

    /// <summary>Distance along the route in metres (the world z).</summary>
    public float S { get; private set; }

    /// <summary>Sideways offset from the road centre in metres.</summary>
    public float Offset { get; set; }

    /// <summary>Lane the car drives in or is moving to: -1, 0 or 1.</summary>
    public int Lane { get; private set; }

    /// <summary>Current speed along the road in m/s (while on its rail).</summary>
    public float Speed { get; set; }

    /// <summary>Speed the car eases back to in m/s.</summary>
    public float BaseSpeed { get; private set; }

    /// <summary>Seconds left before this car can count another crash.</summary>
    public float CooldownLeft { get; set; }

    /// <summary>Seconds left before a car can bump this car again.</summary>
    public float BumpCooldownLeft { get; set; }

    /// <summary>True while the car is knocked off its rail.</summary>
    public bool Knocked => _knocked;

    /// <summary>World position on the ground plane: x, and z (= <see cref="S"/>).</summary>
    public Vector2 WorldPosition => new Vector2(_route.CenterX(S) + Offset, S);

    /// <summary>World velocity on the ground plane (x, z) in m/s.</summary>
    public Vector2 WorldVelocity => _knocked ? _velocity : new Vector2(Speed * _route.Slope(S), Speed);

    /// <summary>Hit box (width, length) in metres, turned by how far the car is yawed away from the road.</summary>
    public Vector2 HitBox
    {
        get
        {
            Vector2 size = _route.Tuning.CarSize(_kind);
            float cos = Mathf.Abs(Mathf.Cos(_yawOffset)), sin = Mathf.Abs(Mathf.Sin(_yawOffset));
            return new Vector2(size.x * cos + size.y * sin, size.x * sin + size.y * cos);
        }
    }

    private void Awake()
    {
        if (_tinted == null || _tinted.Length == 0)
        {
            Debug.LogError("TrafficCar: no tinted renderers assigned. Use a car prefab from Assets/Prefabs (Sedan, Van or Tractor).", this);
            enabled = false;
            return;
        }

        // One paint material per car, shared by its tinted parts: a per-renderer property block
        // would take the car out of URP's SRP Batcher. Cars are pooled, so this runs once per car.
        _paint = new Material(_tinted[0].sharedMaterial);
        foreach (Renderer r in _tinted) r.sharedMaterial = _paint;
    }

    private void OnDestroy()
    {
        if (_paint != null) Destroy(_paint);
    }

    /// <summary>Starts the car driving on the route. Cars are pooled, so this also clears everything a crash left.</summary>
    public void Launch(RouteBuilder route, float s, int lane, float baseSpeed, Color color)
    {
        _route = route;
        S = s;
        Lane = lane;
        Offset = lane * route.Tuning.laneWidth;
        BaseSpeed = baseSpeed;
        Speed = baseSpeed;
        CooldownLeft = 0f;
        BumpCooldownLeft = 0f;
        _knocked = false;
        _velocity = Vector2.zero;
        _yawRate = 0f;
        _knockTime = 0f;
        _yawOffset = 0f;
        _prevYawOffset = 0f;
        _hop = 0f;
        _hopSpeed = 0f;
        _prevHop = 0f;
        _prevS = S;
        _prevOffset = Offset;
        _paint.SetColor(BaseColorId, color);
        Pose(0f);
    }

    /// <summary>
    /// Knocks the car: it leaves its rail and moves freely with this velocity change (world x, z, m/s) and
    /// yaw rate change (rad/s, positive turns right). Hits add up while it is knocked; its speed is capped.
    /// </summary>
    public void Knock(Vector2 deltaVelocity, float deltaYawRate)
    {
        CrashTuning c = _route.Crash;
        if (!_knocked)
        {
            _velocity = WorldVelocity;
            _yawRate = 0f;
            _knockTime = 0f;
            _knocked = true;
        }
        _velocity = Vector2.ClampMagnitude(_velocity + deltaVelocity, c.maxKnockSpeed);
        _yawRate += deltaYawRate;
        if (_hop <= 0f) _hopSpeed = Mathf.Min(c.carHopMax, deltaVelocity.magnitude * c.carHopPerSpeed);
    }

    /// <summary>Moves the car by this many metres (world x, z) without changing its speed.</summary>
    public void Nudge(Vector2 delta)
    {
        float x = _route.CenterX(S) + Offset;
        S += delta.y;
        Offset = x + delta.x - _route.CenterX(S);
    }

    /// <summary>Moves the car one fixed step: free while knocked, otherwise eases to its speed and may change lane (once the truck is far enough along).</summary>
    public void Simulate(float dt, float truckProgress)
    {
        RouteTuning t = _route.Tuning;
        CrashTuning c = _route.Crash;
        _prevS = S;
        _prevOffset = Offset;
        _prevYawOffset = _yawOffset;
        _prevHop = _hop;
        CooldownLeft -= dt;
        BumpCooldownLeft -= dt;

        if (_knocked) StepKnocked(dt);
        else
        {
            S += Speed * dt;
            Speed += (BaseSpeed - Speed) * Mathf.Min(1f, dt * t.carSpeedRecovery);
            if (truckProgress > t.laneChangeFrom && _kind != CarKind.Tractor && _route.Roll() < t.laneChangeRate * dt)
                Lane = Mathf.Clamp(Lane + (_route.Roll() < 0.5f ? -1 : 1), -1, 1);
            Offset += Mathf.Clamp(Lane * t.laneWidth - Offset, -t.laneChangeSpeed * dt, t.laneChangeSpeed * dt);
            _yawOffset *= Mathf.Exp(-c.knockStraighten * dt);
        }

        if (_hop > 0f || _hopSpeed > 0f)
        {
            _hopSpeed -= c.carGravity * dt;
            _hop += _hopSpeed * dt;
            if (_hop <= 0f)
            {
                _hop = 0f;
                _hopSpeed = 0f;
            }
        }
    }

    // Slides and spins on the ground, bounces off the fence, and rejoins the road when it has slowed down
    private void StepKnocked(float dt)
    {
        RouteTuning t = _route.Tuning;
        CrashTuning c = _route.Crash;
        _knockTime += dt;

        float x = _route.CenterX(S) + Offset + _velocity.x * dt;
        S += _velocity.y * dt;
        _velocity *= Mathf.Exp(-c.knockFriction * dt);
        _yawRate *= Mathf.Exp(-c.knockSpinDecay * dt);
        _yawOffset += _yawRate * dt;

        float limit = t.RoadHalf + t.shoulder - HitBox.x / 2f;
        float rel = x - _route.CenterX(S);
        if (Mathf.Abs(rel) > limit)
        {
            float side = Mathf.Sign(rel);
            rel = side * limit;
            if (_velocity.x * side > 0f) _velocity.x = -_velocity.x * c.knockFenceBounce;
        }
        Offset = rel;

        bool slow = _velocity.magnitude <= c.knockRecoverSpeed && _knockTime >= c.knockMinSeconds;
        if (slow || _knockTime >= c.knockMaxSeconds)
        {
            // Back on the rails: drive on in the nearest lane, straightening up on the way
            _knocked = false;
            Speed = Mathf.Max(0f, _velocity.y);
            Lane = Mathf.Clamp(Mathf.RoundToInt(Offset / t.laneWidth), -1, 1);
            _yawOffset = Mathf.Atan2(Mathf.Sin(_yawOffset), Mathf.Cos(_yawOffset));
            _yawRate = 0f;
        }
    }

    private void Update()
    {
        if (_route == null) return;
        Pose(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }

    private void Pose(float t)
    {
        CrashTuning c = _route.Crash;
        float s = Mathf.Lerp(_prevS, S, t);
        float offset = Mathf.Lerp(_prevOffset, Offset, t);
        float yaw = Mathf.Atan(_route.Slope(s)) + Mathf.Lerp(_prevYawOffset, _yawOffset, t);
        float lean = Mathf.Clamp(_yawRate * c.carTiltPerSpin, -c.carTiltMax, c.carTiltMax);
        transform.SetPositionAndRotation(
            new Vector3(_route.CenterX(s) + offset, Mathf.Lerp(_prevHop, _hop, t), s),
            Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, lean));
    }
}
