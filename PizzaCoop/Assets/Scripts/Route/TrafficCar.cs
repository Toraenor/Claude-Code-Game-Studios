using UnityEngine;

/// <summary>The three traffic models; each has its own prefab.</summary>
public enum CarKind { Sedan, Van, Tractor }

/// <summary>
/// A car driving along a lane of the route. Implements story-002 (design/game-brief.md, MVP feature 4),
/// ported from the car part of roadCollisions() in prototypes/pizza-rush-2/index.html.
/// The route creates it when the truck gets close, calls <see cref="Simulate"/> every truck fixed step
/// and handles its collision with the truck. The transform is interpolated between fixed steps.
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

    /// <summary>Which model this prefab is.</summary>
    public CarKind Kind => _kind;

    /// <summary>Distance along the route in metres.</summary>
    public float S { get; private set; }

    /// <summary>Sideways offset from the road centre in metres.</summary>
    public float Offset { get; set; }

    /// <summary>Lane the car drives in or is moving to: -1, 0 or 1.</summary>
    public int Lane { get; private set; }

    /// <summary>Current speed in m/s.</summary>
    public float Speed { get; set; }

    /// <summary>Speed the car eases back to in m/s.</summary>
    public float BaseSpeed { get; private set; }

    /// <summary>Seconds left before this car can count another crash.</summary>
    public float CooldownLeft { get; set; }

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

    /// <summary>Starts the car driving on the route.</summary>
    public void Launch(RouteBuilder route, float s, int lane, float baseSpeed, Color color)
    {
        _route = route;
        S = s;
        Lane = lane;
        Offset = lane * route.Tuning.laneWidth;
        BaseSpeed = baseSpeed;
        Speed = baseSpeed;
        CooldownLeft = 0f;
        _prevS = S;
        _prevOffset = Offset;
        _paint.SetColor(BaseColorId, color);
        Pose(0f);
    }

    /// <summary>Moves the car one fixed step: eases to its speed and may change lane (once the truck is far enough along).</summary>
    public void Simulate(float dt, float truckProgress)
    {
        RouteTuning t = _route.Tuning;
        _prevS = S;
        _prevOffset = Offset;
        S += Speed * dt;
        CooldownLeft -= dt;
        Speed += (BaseSpeed - Speed) * Mathf.Min(1f, dt * t.carSpeedRecovery);
        if (truckProgress > t.laneChangeFrom && _kind != CarKind.Tractor && _route.Roll() < t.laneChangeRate * dt)
            Lane = Mathf.Clamp(Lane + (_route.Roll() < 0.5f ? -1 : 1), -1, 1);
        Offset += Mathf.Clamp(Lane * t.laneWidth - Offset, -t.laneChangeSpeed * dt, t.laneChangeSpeed * dt);
    }

    private void Update()
    {
        if (_route == null) return;
        Pose(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }

    private void Pose(float t)
    {
        float s = Mathf.Lerp(_prevS, S, t);
        float offset = Mathf.Lerp(_prevOffset, Offset, t);
        transform.position = new Vector3(_route.CenterX(s) + offset, 0f, s);
        transform.rotation = Quaternion.Euler(0f, Mathf.Atan(_route.Slope(s)) * Mathf.Rad2Deg, 0f);
    }
}
