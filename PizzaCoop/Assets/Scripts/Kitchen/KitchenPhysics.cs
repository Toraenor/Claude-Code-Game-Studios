using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An item that is not in the cook's hands, in a station or in the rack: on the counter, on the floor,
/// sliding, or in flight. Position and velocity are kitchen-local (x right, y up from the floor, z towards the cab).
/// </summary>
public class LooseItem
{
    /// <summary>The ingredient, pizza or box.</summary>
    public KitchenItem Item { get; }
    /// <summary>Centre of the item's base, in kitchen-local metres.</summary>
    public Vector3 Position;
    /// <summary>Velocity relative to the kitchen, in m/s.</summary>
    public Vector3 Velocity;

    /// <summary>Creates a loose item at rest or moving.</summary>
    public LooseItem(KitchenItem item, Vector3 position, Vector3 velocity)
    {
        Item = item;
        Position = position;
        Velocity = velocity;
    }
}

/// <summary>
/// The kitchen rides the truck. Each fixed step the truck's change of velocity in its own frame
/// (<see cref="TruckController.VelocityDeltaLocal"/>) is reversed and scaled by the inertia, then applied to the
/// loose ingredients, pizzas and boxes, the cook, the oven and the rack. Everything is simulated in the kitchen's
/// local frame, not with world-space rigidbodies. Ported from kitchenStep(), spillRack() and ejectOven() of
/// prototypes/pizza-rush-2/index.html. Implements story-005 (design/game-brief.md, MVP feature 3).
/// Runs after the truck in the fixed step, so it sees the step's velocity change. Without a truck above it
/// (the kitchen test scene) nothing pushes the kitchen, but things still fall and settle.
/// </summary>
[DefaultExecutionOrder(100)]
public class KitchenPhysics : MonoBehaviour
{
    // Numerical tolerances of the scheme (not gameplay values)
    private const float ProbeLift = 0.02f;         // the surface under an item is probed this far above its base
    private const float SurfaceTolerance = 0.03f;  // an item counts as above a surface this far below its top
    private const float GroundTolerance = 0.01f;   // resting on a surface within this
    private const float SolidClearance = 0.05f;    // a station blocks an item whose base is this far below its top

    [SerializeField] private KitchenPhysicsTuning _tuning;

    private Kitchen _kitchen;
    private TruckController _truck;
    private System.Random _random;
    private float _felt;
    private readonly List<LooseItem> _buffer = new List<LooseItem>();

    /// <summary>The kitchen's physics values.</summary>
    public KitchenPhysicsTuning Tuning => _tuning;

    /// <summary>The horizontal push (m/s^2) the cook feels now, smoothed, for the sway gauge.</summary>
    public float Felt => _felt;

    private void Awake()
    {
        _kitchen = GetComponent<Kitchen>();
        if (_tuning == null || _kitchen == null)
        {
            Debug.LogError("KitchenPhysics: the tuning or the Kitchen next to it is missing. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
            return;
        }
        _truck = GetComponentInParent<TruckController>();
        _random = new System.Random(_tuning.seed);
    }

    private void FixedUpdate()
    {
        if (!_kitchen.enabled) return;
        float dt = Time.fixedDeltaTime;
        KitchenPhysicsTuning t = _tuning;

        // What the kitchen feels: the truck's change of velocity, reversed and exaggerated
        Vector3 push = (_truck != null ? -_truck.VelocityDeltaLocal : Vector3.zero) * t.inertia;
        float horizontal = new Vector2(push.x, push.z).magnitude / dt;
        _felt += (horizontal - _felt) * Mathf.Min(1f, dt * t.feltSmoothing);

        if (horizontal > t.rackSpill || push.y < -t.rackSpillUp) SpillRack(push);
        if (!_kitchen.Oven.IsEmpty && (horizontal > t.ovenEject || push.y < -t.rackSpillUp * t.ovenEjectUpFactor)) EjectOven();

        _buffer.Clear();
        _buffer.AddRange(_kitchen.Loose);
        foreach (LooseItem item in _buffer) StepItem(item, dt, push, horizontal);

        _kitchen.Cook.Jolt(push, horizontal, dt);
    }

    // A box falls out of the rack: the last one in it, thrown out to the side
    private void SpillRack(Vector3 push)
    {
        KitchenPhysicsTuning t = _tuning;
        if (!_kitchen.TakeLastRackBox(out KitchenItem box, out Vector3 slot)) return;
        Rect rack = _kitchen.Rack.Footprint;
        float x = t.spillVelocity.x < 0f ? rack.xMin - t.spillOffset.x : rack.xMax + t.spillOffset.x;
        Vector3 position = new Vector3(x, slot.y + t.spillOffset.y, slot.z);
        Vector3 velocity = new Vector3(t.spillVelocity.x + Mathf.Min(0f, push.x) * t.spillCrashShare, t.spillVelocity.y,
            push.z * t.spillCrashShare + Centred(t.spillScatter));
        _kitchen.AddLoose(new LooseItem(box, position, velocity));
        _kitchen.Say("A box fell out!", false);
    }

    // The pizza in the oven is thrown off its side
    private void EjectOven()
    {
        KitchenPhysicsTuning t = _tuning;
        KitchenStation oven = _kitchen.OvenStation;
        Rect footprint = oven.Footprint;
        KitchenItem pizza = _kitchen.Oven.Take();
        float x = t.ejectVelocity.x < 0f ? footprint.xMin - t.ejectOffset.x : footprint.xMax + t.ejectOffset.x;
        Vector3 position = new Vector3(x, oven.Height + t.ejectOffset.y, footprint.center.y);
        Vector3 velocity = new Vector3(t.ejectVelocity.x + Centred(t.ejectScatterX), t.ejectVelocity.y, Centred(t.ejectScatterZ));
        _kitchen.AddLoose(new LooseItem(pizza, position, velocity));
        _kitchen.Say("It flew off the oven!", false);
    }

    private void StepItem(LooseItem item, float dt, Vector3 push, float horizontal)
    {
        KitchenPhysicsTuning t = _tuning;
        float radius = _kitchen.RadiusOf(item.Item);
        Vector3 p = item.Position;
        Vector3 v = item.Velocity;
        float probe = p.y + ProbeLift;
        float ground = GroundAt(p, probe);
        bool resting = p.y <= ground + GroundTolerance;
        float speed = new Vector2(v.x, v.z).magnitude;
        float grip = ground > 0f ? t.counterGrip : t.floorGrip;

        // A resting thing stays put until the push beats the grip; anything moving or in the air feels every push
        if (!resting || speed > t.restSpeed || horizontal > grip)
        {
            v.x += push.x;
            v.z += push.z;
        }
        v.y += push.y - t.gravity * dt;
        p += v * dt;

        Rect floor = _kitchen.Floor;
        Collide(ref p, ref v, radius, floor, true, t.itemWallBounce);
        foreach (KitchenStation station in _kitchen.Stations)
        {
            if (station.Height <= p.y + SolidClearance) continue;
            float reach = station.Kind == StationKind.Counter ? radius * t.counterOverhang : radius;
            Collide(ref p, ref v, reach, station.Footprint, false, t.itemStationBounce);
        }

        float ground2 = GroundAt(p, probe);
        if (p.y <= ground2)
        {
            float impact = -v.y;
            p.y = ground2;
            if (impact > t.bounceMinSpeed)
            {
                v.y = impact * t.bounce;
                v.x += Centred(impact * t.bounceScatter);
                v.z += Centred(impact * t.bounceScatter);
            }
            else v.y = 0f;

            // A pizza that touches the floor is ruined
            if (item.Item.Kind == ItemKind.Pizza && ground2 <= 0f)
            {
                _kitchen.RemoveLoose(item);
                _kitchen.Say("Pizza on the floor!", false);
                return;
            }
            if (v.y == 0f)
            {
                float slow = (ground2 > 0f ? t.counterSlide : t.floorSlide) * dt;
                float s = new Vector2(v.x, v.z).magnitude;
                if (s <= slow) { v.x = 0f; v.z = 0f; }
                else { v.x -= v.x / s * slow; v.z -= v.z / s * slow; }
            }
        }
        item.Position = p;
        item.Velocity = v;
    }

    // Height of the highest work surface under the point, 0 for the floor. The rack has shelves, not a top to stand on.
    private float GroundAt(Vector3 p, float probe)
    {
        float ground = 0f;
        Vector2 at = new Vector2(p.x, p.z);
        foreach (KitchenStation station in _kitchen.Stations)
            if (station.Kind != StationKind.Rack && station.Footprint.Contains(at) && probe >= station.Height - SurfaceTolerance)
                ground = Mathf.Max(ground, station.Height);
        return ground;
    }

    // Keeps a circle on the xz plane inside (wall) or outside (station) a rectangle (x, z as y), bouncing the velocity
    private static void Collide(ref Vector3 p, ref Vector3 v, float radius, Rect rect, bool inside, float restitution)
    {
        float nx, nz, penetration;
        if (inside)
        {
            if (p.x < rect.xMin + radius) { p.x = rect.xMin + radius; if (v.x < 0f) v.x = -v.x * restitution; }
            else if (p.x > rect.xMax - radius) { p.x = rect.xMax - radius; if (v.x > 0f) v.x = -v.x * restitution; }
            if (p.z < rect.yMin + radius) { p.z = rect.yMin + radius; if (v.z < 0f) v.z = -v.z * restitution; }
            else if (p.z > rect.yMax - radius) { p.z = rect.yMax - radius; if (v.z > 0f) v.z = -v.z * restitution; }
            return;
        }
        float cx = Mathf.Clamp(p.x, rect.xMin, rect.xMax);
        float cz = Mathf.Clamp(p.z, rect.yMin, rect.yMax);
        float dx = p.x - cx;
        float dz = p.z - cz;
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        if (d >= radius) return;
        if (d == 0f)
        {
            // Centre inside the footprint: leave by the nearest edge
            float left = p.x - rect.xMin, right = rect.xMax - p.x, back = p.z - rect.yMin, front = rect.yMax - p.z;
            float m = Mathf.Min(left, right, back, front);
            nx = m == left ? -1f : m == right ? 1f : 0f;
            nz = m == back ? -1f : m == front ? 1f : 0f;
            if (nx != 0f && nz != 0f) nz = 0f;
            penetration = m + radius;
        }
        else
        {
            nx = dx / d;
            nz = dz / d;
            penetration = radius - d;
        }
        p.x += nx * penetration;
        p.z += nz * penetration;
        float along = v.x * nx + v.z * nz;
        if (along < 0f)
        {
            v.x -= (1f + restitution) * along * nx;
            v.z -= (1f + restitution) * along * nz;
        }
    }

    // A random amount between -span/2 and +span/2
    private float Centred(float span) => ((float)_random.NextDouble() - 0.5f) * span;
}
