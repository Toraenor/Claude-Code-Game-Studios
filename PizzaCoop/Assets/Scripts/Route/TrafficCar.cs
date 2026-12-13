using UnityEngine;

/// <summary>The three traffic models; each has its own prefab.</summary>
public enum CarKind { Sedan, Van, Tractor }

/// <summary>
/// A car driving along a rail: a lane of the route, or a loop of the city (story 007). Implements story-002 (design/game-brief.md, MVP feature 4),
/// ported from the car part of roadCollisions() in prototypes/pizza-rush-2/index.html, and the knocked state
/// of story-006.
/// Its world (the route or the city) creates it, calls <see cref="Simulate"/> every truck fixed step
/// and handles its collisions. The transform is interpolated between fixed steps.
/// On its rail it is described by a distance <see cref="S"/> along the rail (on the route, the world z) and a sideways <see cref="Offset"/>.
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

    private IDriveWorld _world;
    private ICarRail _rail;
    private Material _paint;
    private Vector2 _position;       // world (x, z)
    private Vector2 _prevPosition;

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

    /// <summary>Distance along the rail in metres (on the route, the world z).</summary>
    public float S { get; private set; }

    /// <summary>Sideways offset from the rail in metres.</summary>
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

    /// <summary>World position on the ground plane (x, z).</summary>
    public Vector2 WorldPosition => _position;

    /// <summary>World velocity on the ground plane (x, z) in m/s.</summary>
    public Vector2 WorldVelocity => _knocked ? _velocity : Speed * _rail.Direction(S);

    /// <summary>Hit box (width, length) in metres turned to the world axes: by the rail's direction and by how far the car is yawed away from it.</summary>
    public Vector2 HitBox
    {
        get
        {
            Vector2 size = _world.Tuning.CarSize(_kind);
            float yaw = _rail.HitBoxYaw(S) + _yawOffset;
            float cos = Mathf.Abs(Mathf.Cos(yaw)), sin = Mathf.Abs(Mathf.Sin(yaw));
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

    private void OnEnable() => RushMeter.Register(this);

    private void OnDisable() => RushMeter.Unregister(this);

    private void OnDestroy()
    {
        if (_paint != null) Destroy(_paint);
    }

    /// <summary>Starts the car driving on the route. Cars are pooled, so this also clears everything a crash left.</summary>
    public void Launch(IDriveWorld world, ICarRail rail, float s, int lane, float baseSpeed, Color color)
    {
        _world = world;
        _rail = rail;
        S = s;
        Lane = lane;
        Offset = rail.LaneOffset(lane);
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
        _position = rail.ToWorld(S, Offset);
        _prevPosition = _position;
        _paint.SetColor(BaseColorId, color);
        Pose(0f);
    }

    /// <summary>
    /// Knocks the car: it leaves its rail and moves freely with this velocity change (world x, z, m/s) and
    /// yaw rate change (rad/s, positive turns right). Hits add up while it is knocked; its speed is capped.
    /// </summary>
    public void Knock(Vector2 deltaVelocity, float deltaYawRate)
    {
        CrashTuning c = _world.Crash;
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
        _position += delta;
        _rail.ToRail(_position, out float s, out float offset);
        S = s;
        Offset = offset;
    }

    /// <summary>Moves the car one fixed step: free while knocked, otherwise eases to its speed and may change lane (when <paramref name="mayChangeLane"/>).</summary>
    public void Simulate(float dt, bool mayChangeLane)
    {
        RouteTuning t = _world.Tuning;
        CrashTuning c = _world.Crash;
        _prevPosition = _position;
        _prevYawOffset = _yawOffset;
        _prevHop = _hop;
        CooldownLeft -= dt;
        BumpCooldownLeft -= dt;

        if (_knocked) StepKnocked(dt);
        else
        {
            S += Speed * dt;
            Speed += (BaseSpeed - Speed) * Mathf.Min(1f, dt * t.carSpeedRecovery);
            if (mayChangeLane && _kind != CarKind.Tractor && _world.Roll() < t.laneChangeRate * dt)
                Lane = Mathf.Clamp(Lane + (_world.Roll() < 0.5f ? -1 : 1), -1, 1);
            Offset += Mathf.Clamp(_rail.LaneOffset(Lane) - Offset, -t.laneChangeSpeed * dt, t.laneChangeSpeed * dt);
            _yawOffset *= Mathf.Exp(-c.knockStraighten * dt);
            _position = _rail.ToWorld(S, Offset);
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

    // Slides and spins on the ground, bounces off the fence or walls, and rejoins the road when it has slowed down
    private void StepKnocked(float dt)
    {
        CrashTuning c = _world.Crash;
        _knockTime += dt;

        Vector2 position = _position + _velocity * dt;
        _velocity *= Mathf.Exp(-c.knockFriction * dt);
        _yawRate *= Mathf.Exp(-c.knockSpinDecay * dt);
        _yawOffset += _yawRate * dt;

        _world.ConfineCar(ref position, ref _velocity, HitBox, c.knockFenceBounce);
        _position = position;
        _rail.ToRail(_position, out float s, out float offset);
        S = s;
        Offset = offset;

        bool slow = _velocity.magnitude <= c.knockRecoverSpeed && _knockTime >= c.knockMinSeconds;
        if (slow || _knockTime >= c.knockMaxSeconds)
        {
            // Back on the rails: drive on in the nearest lane, straightening up on the way
            _knocked = false;
            Vector2 direction = _rail.Direction(S);
            Speed = Mathf.Max(0f, Vector2.Dot(_velocity, direction) / direction.sqrMagnitude);
            Lane = _rail.NearestLane(Offset);
            _yawOffset = Mathf.Atan2(Mathf.Sin(_yawOffset), Mathf.Cos(_yawOffset));
            _yawRate = 0f;
        }
    }

    private void Update()
    {
        if (_rail == null) return;
        Pose(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }

    private void Pose(float t)
    {
        CrashTuning c = _world.Crash;
        Vector2 position = Vector2.Lerp(_prevPosition, _position, t);
        Vector2 direction = _rail.Direction(S);
        float yaw = Mathf.Atan2(direction.x, direction.y) + Mathf.Lerp(_prevYawOffset, _yawOffset, t);
        float lean = Mathf.Clamp(_yawRate * c.carTiltPerSpin, -c.carTiltMax, c.carTiltMax);
        transform.SetPositionAndRotation(
            new Vector3(position.x, Mathf.Lerp(_prevHop, _hop, t), position.y),
            Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, lean));
    }
}
