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
    /// <summary>Knocked loose by an obstacle or a crash: until it comes to rest it can leave the surface it was on.</summary>
    public bool Knocked;

    /// <summary>Creates a loose item at rest or moving.</summary>
    public LooseItem(KitchenItem item, Vector3 position, Vector3 velocity)
    {
        Item = item;
        Position = position;
        Velocity = velocity;
    }
}

/// <summary>
/// Told by a machine whose items stand for several pieces (a pile of patties): a hit then takes pieces off the pile
/// instead of the whole pile at once.
/// </summary>
public interface IItemPieces
{
    /// <summary>How many pieces this item stands for, 1 for anything that is not a pile.</summary>
    int PiecesOf(KitchenItem item);
    /// <summary>Takes one piece off a pile of two or more and returns it as an item of its own.</summary>
    KitchenItem SplitOne(KitchenItem item);
}

/// <summary>
/// The kitchen rides the truck. Each fixed step the truck's change of velocity in its own frame
/// (<see cref="TruckController.VelocityDeltaLocal"/>) is reversed and scaled by the inertia, then applied to the
/// loose ingredients, pizzas and boxes, the cook, the oven and the rack. Everything is simulated in the kitchen's
/// local frame, not with world-space rigidbodies. Ported from kitchenStep(), spillRack() and ejectOven() of
/// prototypes/pizza-rush-2/index.html. Implements story-005 (design/game-brief.md, MVP feature 3).
/// Steering, drifting and braking only slide things about on their surface. An obstacle or a crash knocks a quarter
/// to a half of everything loose (story 033): ingredients fly out of the back window, pizzas and boxes land on the floor.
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
    private float _knockWait;
    private float _crash = -1f;   // severity of a crash since the last step, below 0 for none
    private readonly List<LooseItem> _buffer = new List<LooseItem>();
    private readonly List<System.Action> _things = new List<System.Action>();

    /// <summary>The kitchen's physics values.</summary>
    public KitchenPhysicsTuning Tuning => _tuning;

    /// <summary>The horizontal push (m/s^2) the cook feels now, smoothed, for the sway gauge.</summary>
    public float Felt => _felt;

    /// <summary>Food on its way out of the back window or on the road.</summary>
    public LostFood Lost { get; private set; }

    /// <summary>Set by a machine that makes piles; null when every item is one piece.</summary>
    public IItemPieces Pieces { get; set; }

    /// <summary>Raised when an obstacle or a crash knocks things loose: how many, out of how many.</summary>
    public event System.Action<int, int> KnockedLoose;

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
        Lost = new LostFood(_tuning, _random);
    }

    private void OnEnable()
    {
        if (_truck != null) _truck.OnHit += OnTruckHit;
    }

    private void OnDisable()
    {
        if (_truck != null) _truck.OnHit -= OnTruckHit;
    }

    private void OnTruckHit(TruckHit hit)
    {
        if (hit.IsCrash) _crash = Mathf.Max(_crash, hit.Severity);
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

        float jolt = _truck != null ? _truck.VelocityDeltaLocal.y : 0f;
        _knockWait -= dt;
        if (_knockWait <= 0f && (_crash >= 0f || jolt >= t.knockJolt))
        {
            _knockWait = t.knockCooldown;
            Knock(Mathf.Max(_crash, Mathf.InverseLerp(t.knockJolt, t.knockJoltMax, jolt)), push);
        }
        _crash = -1f;

        _buffer.Clear();
        _buffer.AddRange(_kitchen.Loose);
        foreach (LooseItem item in _buffer) StepItem(item, dt, push, horizontal);

        _kitchen.Cook.Jolt(push, horizontal, dt);
    }

    /// <summary>
    /// How many of <paramref name="things"/> a hit of this severity (0..1) knocks loose: always between the smallest and
    /// the largest share of the tuning. A single thing cannot be shared out, so the share is its chance instead.
    /// </summary>
    /// <param name="roll">A random number from 0 to 1, for the single thing.</param>
    public int HowMany(int things, float severity, float roll)
    {
        float share = Mathf.Lerp(_tuning.knockShareMin, _tuning.knockShareMax, severity);
        if (things <= 1) return things == 1 && roll < share ? 1 : 0;
        int most = Mathf.Max(1, Mathf.FloorToInt(things * _tuning.knockShareMax));
        int least = Mathf.Min(most, Mathf.CeilToInt(things * _tuning.knockShareMin));
        return Mathf.Clamp(Mathf.RoundToInt(things * share), least, most);
    }

    /// <summary>
    /// Knocks a share of everything loose: what lies on the counter or another surface, what the cook holds, the pizza in
    /// the oven and the boxes in the rack. What already lies on the floor does not count.
    /// </summary>
    public void Knock(float severity, Vector3 push)
    {
        _things.Clear();
        foreach (LooseItem lying in _kitchen.Loose)
            if (SurfaceUnder(lying.Position, lying.Position.y + ProbeLift) != null)
                for (int i = PiecesOf(lying.Item); i > 0; i--) _things.Add(() => KnockOff(lying));
        if (_kitchen.Held != null)
            for (int i = PiecesOf(_kitchen.Held); i > 0; i--) _things.Add(KnockOutOfHands);
        if (!_kitchen.Oven.IsEmpty) _things.Add(EjectOven);
        for (int i = _kitchen.BoxesInRack; i > 0; i--) _things.Add(() => SpillRack(push));

        int all = _things.Count, count = HowMany(all, severity, (float)_random.NextDouble());
        for (int i = 0; i < count; i++)
        {
            int pick = _random.Next(i, all);
            (_things[i], _things[pick]) = (_things[pick], _things[i]);
            _things[i]();
        }
        if (count > 0) KnockedLoose?.Invoke(count, all);
    }

    /// <summary>
    /// Sends an item out of the back window for good. The one way out for every machine: the caller has already taken
    /// the item out of the kitchen, and says where it was (kitchen-local).
    /// </summary>
    public void Lose(KitchenItem item, Vector3 from) => Lost.Send(item, from);

    /// <summary>Moves the lost food for one frame; the kitchen calls it just before it draws its items.</summary>
    public void TickLost(float dt)
    {
        int landed = Lost.Tick(dt, transform, _truck != null ? _truck.Velocity : Vector3.zero, GameSettings.ReduceEffects ? 0.3f : 1f);
        if (landed > 0) AudioDirector.Play(Sfx.Splat, 0.5f);
    }

    private int PiecesOf(KitchenItem item) => Pieces != null ? Pieces.PiecesOf(item) : 1;

    private void KnockOff(LooseItem lying)
    {
        if (lying.Item.Kind == ItemKind.Ingredient)
        {
            bool whole = PiecesOf(lying.Item) <= 1;
            if (whole) _kitchen.RemoveLoose(lying);
            Lose(whole ? lying.Item : Pieces.SplitOne(lying.Item), lying.Position);
            _kitchen.Say("Out of the window!", false);
            return;
        }
        // Off the surface, towards the aisle down the middle of the kitchen
        float aisle = lying.Position.x > _kitchen.Floor.center.x ? -1f : 1f;
        lying.Knocked = true;
        lying.Velocity = new Vector3(aisle * _tuning.knockThrow.x, _tuning.knockThrow.y, Centred(_tuning.ejectScatterZ));
    }

    private void KnockOutOfHands()
    {
        KitchenItem held = _kitchen.Held;
        if (held.Kind != ItemKind.Ingredient)
        {
            _kitchen.DropHeld();
            return;
        }
        Vector3 from = new Vector3(_kitchen.Cook.Position.x, _kitchen.Cook.Height + _tuning.dropHeight, _kitchen.Cook.Position.y);
        Lose(PiecesOf(held) > 1 ? Pieces.SplitOne(held) : _kitchen.LoseHeld(), from);
        _kitchen.Say("Out of the window!", false);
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
        _kitchen.AddLoose(new LooseItem(box, position, velocity) { Knocked = true });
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
        _kitchen.AddLoose(new LooseItem(pizza, position, velocity) { Knocked = true });
        _kitchen.Say("It flew off the oven!", false);
    }

    private void StepItem(LooseItem item, float dt, Vector3 push, float horizontal)
    {
        KitchenPhysicsTuning t = _tuning;
        float radius = _kitchen.RadiusOf(item.Item);
        Vector3 p = item.Position;
        Vector3 v = item.Velocity;
        float probe = p.y + ProbeLift;
        KitchenStation surface = SurfaceUnder(p, probe);
        float ground = surface != null ? surface.Height : 0f;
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

        // Driving never throws a thing off its surface: it slides to the edge and stops there
        if (surface != null && !item.Knocked) KeepOn(ref p, ref v, radius * (1f - t.counterOverhang), surface.Footprint);

        KitchenStation surface2 = SurfaceUnder(p, probe);
        float ground2 = surface2 != null ? surface2.Height : 0f;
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
                if (s <= slow) { v.x = 0f; v.z = 0f; item.Knocked = false; }
                else { v.x -= v.x / s * slow; v.z -= v.z / s * slow; }
            }
        }
        item.Position = p;
        item.Velocity = v;
    }

    // The highest work surface under the point, null for the floor. The rack has shelves, not a top to stand on.
    private KitchenStation SurfaceUnder(Vector3 p, float probe)
    {
        KitchenStation best = null;
        Vector2 at = new Vector2(p.x, p.z);
        foreach (KitchenStation station in _kitchen.Stations)
            if (station.Kind != StationKind.Rack && station.Footprint.Contains(at) && probe >= station.Height - SurfaceTolerance
                && (best == null || station.Height > best.Height))
                best = station;
        return best;
    }

    // Keeps a point this far inside the edges of a surface; whatever speed took it there is gone
    private static void KeepOn(ref Vector3 p, ref Vector3 v, float inset, Rect top)
    {
        float insetX = Mathf.Min(inset, top.width / 2f), insetZ = Mathf.Min(inset, top.height / 2f);
        float x = Mathf.Clamp(p.x, top.xMin + insetX, top.xMax - insetX), z = Mathf.Clamp(p.z, top.yMin + insetZ, top.yMax - insetZ);
        if (x != p.x) { p.x = x; v.x = 0f; }
        if (z != p.z) { p.z = z; v.z = 0f; }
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
