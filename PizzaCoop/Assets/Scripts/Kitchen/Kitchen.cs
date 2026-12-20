using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>What the act button does right now: its prompt, and the action (null when the prompt only says why nothing can be done).</summary>
public readonly struct KitchenAction
{
    /// <summary>The prompt shown over the cook.</summary>
    public readonly string Label;
    /// <summary>What pressing act does, or null.</summary>
    public readonly Action Run;
    /// <summary>The station, machine or item the action is done to, highlighted for the cook; null for none.</summary>
    public readonly Transform Target;

    /// <summary>Creates an action; leave <paramref name="run"/> null for a prompt that does nothing.</summary>
    public KitchenAction(string label, Action run = null, Transform target = null)
    {
        Label = label;
        Run = run;
        Target = target;
    }
}

/// <summary>What happened when the rack was asked for a customer's pizza (story 018).</summary>
public enum HandOver { Delivered, EmptyRack, WrongPizza }

/// <summary>
/// The truck kitchen: its stations, what is on the counter, in the oven, in the rack and in the cook's
/// hands, and the orders. Lives under the truck body, so everything in it is placed in kitchen-local
/// metres (x right, z towards the cab). Decides what the cook's act button does (ported from plan()
/// and boxIt() of prototypes/pizza-rush-2/index.html) and keeps the item visuals in place.
/// Implements story-003 (design/game-brief.md, MVP feature 5). Items that are not held, in the oven or in the
/// rack are <see cref="LooseItem"/>s (on the counter, on the floor, in flight); <see cref="KitchenPhysics"/>
/// moves them with the truck (story 005, MVP feature 3).
/// </summary>
public class Kitchen : MonoBehaviour, IKitchenHost
{
    [SerializeField] private KitchenTuning _tuning;
    [Tooltip("The walkable floor in kitchen-local metres: x, z (as y), width, depth.")]
    [SerializeField] private Rect _floor = new Rect(-1.12f, -3.05f, 2.24f, 4.5f);

    [Header("Item visuals (plain prefabs; an ingredient's looks are on its asset, story 020)")]
    [Tooltip("Has a 'Base' child; each topping's own look is placed on it.")]
    [SerializeField] private GameObject _pizzaPrefab;
    [SerializeField] private GameObject _boxPrefab;
    [SerializeField] private Color _rawColor = new Color(0.93f, 0.85f, 0.66f);
    [SerializeField] private Color _bakedColor = new Color(0.85f, 0.58f, 0.25f);
    [SerializeField] private Color _burntColor = new Color(0.16f, 0.11f, 0.08f);
    [Tooltip("A box's colour once it is fully cold (story 034); its own colour while hot.")]
    [SerializeField] private Color _coldBoxColor = new Color(0.62f, 0.68f, 0.74f);
    [Tooltip("Height (m) of a carried item above the floor, and how far ahead of the cook it is held.")]
    [SerializeField] private float _carryHeight = 0.85f;
    [SerializeField] private float _carryAhead = 0.35f;

    // A pizza counts as on the counter top when its base is within this of the top (m)
    private const float CounterSurfaceTolerance = 0.05f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private CookController _cook;
    private CookCharacter _character;
    private KitchenStation[] _bins;
    private KitchenStation _counter;
    private KitchenStation _trash;
    private KitchenStation _rack;
    private KitchenStation[] _stations;
    private KitchenMachine[] _machines;

    private readonly List<LooseItem> _loose = new List<LooseItem>();
    private KitchenPhysics _physics;
    private KitchenItem[] _rackBoxes;
    private readonly Dictionary<KitchenItem, Transform> _visuals = new Dictionary<KitchenItem, Transform>();
    private readonly HashSet<KitchenItem> _live = new HashSet<KitchenItem>();
    // How many toppings each pizza visual already shows
    private readonly Dictionary<Transform, int> _toppingsShown = new Dictionary<Transform, int>();
    private MaterialPropertyBlock _block;
    private float _hotSeconds = float.PositiveInfinity, _coolingSeconds = 1f;
    private Color? _boxColor;
    // Each box visual's body and the cold step it was last tinted at (story 034): tinted only once it starts to cool,
    // and again only when the shade moves a step, so hot boxes keep no property block and nothing is set every frame
    private const int ColdSteps = 24;
    private readonly Dictionary<Transform, (Renderer Body, int Step)> _boxLooks = new Dictionary<Transform, (Renderer, int)>();

    /// <summary>The kitchen's tuning values.</summary>
    public KitchenTuning Tuning => _tuning;
    /// <summary>The orders of this shift.</summary>
    public OrderList Orders { get; private set; }
    /// <summary>The machines (story 020): the oven and any other, each asked through the one contract.</summary>
    public IReadOnlyList<KitchenMachine> Machines => _machines;
    /// <summary>What the cook is carrying, or null.</summary>
    public KitchenItem Held { get; private set; }
    /// <summary>The cook.</summary>
    public CookController Cook => _cook;
    /// <summary>The physics that moves the kitchen's contents with the truck.</summary>
    public KitchenPhysics Physics => _physics;
    /// <summary>Everything lying about: on the counter, on the floor, sliding or flying.</summary>
    public IReadOnlyList<LooseItem> Loose => _loose;
    /// <summary>Every station.</summary>
    public IReadOnlyList<KitchenStation> Stations => _stations;
    /// <summary>The delivery rack.</summary>
    public KitchenStation Rack => _rack;
    /// <summary>The walkable floor in kitchen-local metres: x, z (as y), width, depth.</summary>
    public Rect Floor => _floor;
    /// <summary>Boxes standing in the rack right now.</summary>
    public int BoxesInRack => _rackBoxes.Count(b => b != null);
    /// <summary>True when every open order is covered by a box standing in the rack (not in the cook's hands, not on the floor).</summary>
    public bool AllBoxedInRack => Orders.CoveredBy(RackToppings()) == Orders.Open.Count;

    /// <summary>True when a box of this pizza stands in the rack.</summary>
    public bool RackHolds(Recipe recipe) => Array.Exists(_rackBoxes, b => b != null && recipe.Matches(b.Toppings));

    /// <summary>
    /// Lets boxes cool (story 034): hot for <paramref name="hotSeconds"/> after boxing, cold <paramref name="coolingSeconds"/>
    /// later. Set by the delivery shift; without it boxes never cool.
    /// </summary>
    public void SetCooling(float hotSeconds, float coolingSeconds)
    {
        _hotSeconds = hotSeconds;
        _coolingSeconds = coolingSeconds;
    }

    /// <summary>How cold a box is now: 0 hot, 1 cold.</summary>
    public float ColdShareOf(KitchenItem box) => RunStats.ColdShare(Time.time - box.BoxedAt, _hotSeconds, _coolingSeconds);

    /// <summary>How cold the box of this pizza the rack would hand over next is (the oldest), or 0 when there is none.</summary>
    public float ColdShareFor(Recipe recipe)
    {
        int slot = OldestInRack(recipe);
        return slot < 0 ? 0f : ColdShareOf(_rackBoxes[slot]);
    }

    // The rack slot of the oldest box of this pizza, or -1
    private int OldestInRack(Recipe recipe)
    {
        int best = -1;
        for (int i = 0; i < _rackBoxes.Length; i++)
            if (_rackBoxes[i] != null && recipe.Matches(_rackBoxes[i].Toppings) && (best < 0 || _rackBoxes[i].BoxedAt < _rackBoxes[best].BoxedAt))
                best = i;
        return best;
    }

    /// <summary>Raised with a short message for the players and whether it is good news.</summary>
    public event Action<string, bool> Said;

    /// <summary>Raised when the cook loses what they hold (<see cref="DropHeld"/>); the cook's character plays its "oops" (story 013).</summary>
    public event Action HeldDropped;

    /// <summary>
    /// Runs the kitchen with these values instead of the prefab's (story 019, called by <see cref="ShiftLoader"/> before
    /// Awake): recipes, order seed, oven. Null keeps the prefab's.
    /// </summary>
    public void UseShift(KitchenTuning tuning)
    {
        if (tuning != null) _tuning = tuning;
    }

    private void Awake()
    {
        // Story 020: the layout (stations and machines) is placed when the run starts, from the tuning's link. One already
        // under the kitchen (placed by a prototype's scene builder) is used as it is.
        KitchenLayout layout = GetComponentInChildren<KitchenLayout>();
        if (layout == null && _tuning != null && _tuning.layout != null) layout = Instantiate(_tuning.layout, transform, false);
        string missing = layout != null ? layout.Missing() : null;
        if (_tuning != null && (layout == null || missing != null))
        {
            Debug.LogError(layout == null
                ? "Kitchen: KitchenTuning '" + _tuning.name + "' links no layout. Link one of Assets/Prefabs/Layouts (NaplesLayout for Naples)."
                : "Kitchen: layout '" + layout.name.Replace("(Clone)", "") + "' has no " + missing + ". Every layout needs a counter, a trash can and a rack.", this);
            enabled = false;
            return;
        }
        _cook = GetComponentInChildren<CookController>();
        _character = _cook != null ? _cook.GetComponent<CookCharacter>() : null;   // optional (story 013)
        _stations = GetComponentsInChildren<KitchenStation>();
        _bins = _stations.Where(s => s.Kind == StationKind.Bin).ToArray();
        _counter = _stations.FirstOrDefault(s => s.Kind == StationKind.Counter);
        // A machine missing its references logs it itself and is left out
        _machines = GetComponentsInChildren<KitchenMachine>().Where(m => m.Valid()).ToArray();
        _trash = _stations.FirstOrDefault(s => s.Kind == StationKind.Trash);
        _rack = _stations.FirstOrDefault(s => s.Kind == StationKind.Rack);
        _physics = GetComponent<KitchenPhysics>();
        if (_tuning == null || _physics == null || _physics.Tuning == null || _pizzaPrefab == null || _boxPrefab == null || _cook == null
            || _bins.Length == 0 || _counter == null || _trash == null || _rack == null || _rack.Slots == null
            || _bins.Any(b => b.Ingredient == null || b.Ingredient.looseLook == null)
            || _tuning.recipes.Any(r => r.toppings == null || r.toppings.Length == 0 || r.toppings.Any(t => t == null)))
        {
            Debug.LogError("Kitchen: tuning, KitchenPhysics (with its tuning), item prefabs, the cook, a station, a bin's ingredient (with its loose look) or a recipe's topping is missing. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab) and the ingredients of Assets/Data/Ingredients.", this);
            enabled = false;
            return;
        }
        Orders = new OrderList(_tuning.recipes, _tuning.openOrders, _tuning.maxSameRecipe, _tuning.orderSeed);
        foreach (KitchenMachine machine in _machines) machine.Attach(this);
        _rackBoxes = new KitchenItem[_rack.Slots.Length];
        _block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        foreach (KitchenMachine machine in _machines) machine.Tick(Time.deltaTime);
    }

    private void LateUpdate()
    {
        _physics.TickLost(Time.deltaTime);
        SyncBoxes();
        SyncVisuals();
    }

    private IEnumerable<IReadOnlyList<IngredientDefinition>> RackToppings() => _rackBoxes.Where(b => b != null).Select(b => b.Toppings);

    /// <summary>
    /// Tells the orders where the boxes are, so the board shows BOXED (in the rack or the cook's hands) and FLOOR! (lying
    /// about) for the right orders (story 018). Run every frame and after anything that moves a box.
    /// </summary>
    public void SyncBoxes()
    {
        if (Orders == null) return;
        IEnumerable<IReadOnlyList<IngredientDefinition>> kept = RackToppings();
        if (Held != null && Held.Kind == ItemKind.Box) kept = kept.Append(Held.Toppings);
        Orders.SyncBoxes(kept, _loose.Where(l => l.Item.Kind == ItemKind.Box).Select(l => l.Item.Toppings));
    }

    /// <summary>Moves a circle of the given radius out of every station and back inside the floor.</summary>
    public Vector2 PushOut(Vector2 p, float radius)
    {
        foreach (KitchenStation s in _stations)
        {
            Rect r = s.Footprint;
            Vector2 closest = new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
            Vector2 d = p - closest;
            float len = d.magnitude;
            if (len >= radius) continue;
            if (len > 0f)
            {
                p += d / len * (radius - len);
                continue;
            }
            // Centre inside the footprint: leave by the nearest edge
            float left = p.x - r.xMin, right = r.xMax - p.x, back = p.y - r.yMin, front = r.yMax - p.y;
            float m = Mathf.Min(left, right, back, front);
            if (m == left) p.x = r.xMin - radius;
            else if (m == right) p.x = r.xMax + radius;
            else if (m == back) p.y = r.yMin - radius;
            else p.y = r.yMax + radius;
        }
        p.x = Mathf.Clamp(p.x, _floor.xMin + radius, _floor.xMax - radius);
        p.y = Mathf.Clamp(p.y, _floor.yMin + radius, _floor.yMax - radius);
        return p;
    }

    /// <summary>
    /// What the act button does for a cook standing at <paramref name="cook"/> (kitchen-local x, z) and facing
    /// <paramref name="facing"/> (a unit vector, or zero for no facing), or null for nothing. Everything within reach of
    /// the cook's centre may be used; the one nearest the point <see cref="KitchenTuning.aimAhead"/> in front of the cook
    /// wins, so the crate the cook stands at or faces wins over the one beside it (the user's report of 2026-12-20). On an
    /// exact tie the order below decides. A prompt that only says what to do next is shown when nothing is in reach.
    /// </summary>
    public KitchenAction? Plan(Vector2 cook, Vector2 facing)
    {
        Vector2 aim = cook + facing * _tuning.aimAhead;
        Pick pick = Pick.None;
        KitchenItem h = Held;
        if (h == null)
        {
            OfferMachines(ref pick, cook, aim, null);
            for (int i = 0; i < _loose.Count; i++)
            {
                LooseItem lying = _loose[i];
                if (EdgeGap(cook, lying) >= _tuning.reach) continue;
                float gap = EdgeGap(aim, lying);
                if (pick.Beats(gap)) pick.Take(gap, new KitchenAction("Pick up " + NameOf(lying.Item), () =>
                {
                    Held = lying.Item;
                    _loose.Remove(lying);
                }), VisualOf(lying.Item));
            }
            int lastBox = Array.FindLastIndex(_rackBoxes, b => b != null);
            if (lastBox >= 0) Offer(ref pick, cook, aim, _rack, () => new KitchenAction("Take a box out", () =>
            {
                Held = _rackBoxes[lastBox];
                _rackBoxes[lastBox] = null;
            }));
            for (int i = 0; i < _bins.Length; i++)
            {
                IngredientDefinition kind = _bins[i].Ingredient;
                Offer(ref pick, cook, aim, _bins[i], () => new KitchenAction("Take " + kind.displayName, () => Held = KitchenItem.FromBin(kind)));
            }
            return pick.Result;
        }

        Offer(ref pick, cook, aim, _trash, () => new KitchenAction("Throw away", () =>
        {
            Held = null;
            SyncBoxes();
        }));
        OfferMachines(ref pick, cook, aim, h);

        if (h.Kind == ItemKind.Box)
        {
            int free = Array.IndexOf(_rackBoxes, null);
            if (free >= 0) Offer(ref pick, cook, aim, _rack, () => new KitchenAction("Put back in the rack", () =>
            {
                _rackBoxes[free] = h;
                Held = null;
                SyncBoxes();
            }));
            return pick.Result ?? new KitchenAction("Take it to the rack or the trash");
        }

        if (h.Kind == ItemKind.Pizza)
        {
            Offer(ref pick, cook, aim, _rack, () => new KitchenAction("Box it", () => BoxIt(h)));
            Offer(ref pick, cook, aim, _counter, () => new KitchenAction("Put on counter", () => PlaceOnCounter(cook, h)));
            return pick.Result ?? new KitchenAction("Carry it to the counter");
        }

        // A raw ingredient
        if (h.Ingredient.isBase)
        {
            Offer(ref pick, cook, aim, _counter, () => new KitchenAction("Roll out the dough", () => PlaceOnCounter(cook, KitchenItem.NewBase())));
            OfferOwnBins(ref pick, cook, aim, h.Ingredient);
            return pick.Result ?? new KitchenAction("Take the dough to the counter");
        }
        for (int i = 0; i < _loose.Count; i++)
        {
            LooseItem target = _loose[i];
            if (!OnCounter(target) || CentreGap(cook, target) >= _tuning.counterPizzaReach) continue;
            float gap = EdgeGap(aim, target);
            if (pick.Beats(gap)) pick.Take(gap, AddTopping(target, h), VisualOf(target.Item));
        }
        OfferOwnBins(ref pick, cook, aim, h.Ingredient);
        return pick.Result ?? new KitchenAction("Put it on a pizza on the counter");
    }

    /// <summary>What the act button does for a cook at <paramref name="cook"/> with no facing: the nearest thing in reach wins.</summary>
    public KitchenAction? Plan(Vector2 cook) => Plan(cook, Vector2.zero);

    /// <summary>The visual of an item in the kitchen (lying about, held, in a machine or the rack), or null before it has one.</summary>
    public Transform VisualOf(KitchenItem item) => item != null && _visuals.TryGetValue(item, out Transform visual) ? visual : null;

    // The best action found so far, what it is done to, and how far that is from the cook's aim point
    private struct Pick
    {
        public float Gap;
        public KitchenAction? Action;
        public Transform Target;

        public static Pick None => new Pick { Gap = float.MaxValue };

        // Strictly nearer, so on a tie the one offered first keeps the button
        public bool Beats(float gap) => gap < Gap;

        public void Take(float gap, KitchenAction? action, Transform target)
        {
            Gap = gap;
            Action = action;
            Target = target;
        }

        // The winner, carrying its target
        public KitchenAction? Result => Action.HasValue ? new KitchenAction(Action.Value.Label, Action.Value.Run, Target) : (KitchenAction?)null;
    }

    // A station within reach of the cook's centre, ranked by its gap to the aim point; the action is only made when it wins
    private void Offer(ref Pick pick, Vector2 cook, Vector2 aim, KitchenStation station, Func<KitchenAction> action)
    {
        if (!Near(cook, station)) return;
        float gap = Gap(aim, station);
        if (pick.Beats(gap)) pick.Take(gap, action(), station.transform);
    }

    private void OfferOwnBins(ref Pick pick, Vector2 cook, Vector2 aim, IngredientDefinition ingredient)
    {
        for (int i = 0; i < _bins.Length; i++)
            if (_bins[i].Ingredient == ingredient) Offer(ref pick, cook, aim, _bins[i], () => new KitchenAction("Put it back", () => Held = null));
    }

    // What a held topping does to a pizza on the counter
    private KitchenAction AddTopping(LooseItem target, KitchenItem h)
    {
        KitchenItem pizza = target.Item;
        if (pizza.HasTopping(h.Ingredient)) return new KitchenAction("Already has " + h.Ingredient.displayName);
        if (pizza.CookSeconds > _tuning.toppingCookLimit) return new KitchenAction("Too late, it is baked");
        return new KitchenAction("Add " + h.Ingredient.displayName, () =>
        {
            Held = null;
            // A topping thrown at a pizza that is sliding or in the air misses it
            KitchenPhysicsTuning physics = _physics.Tuning;
            float speed = new Vector2(target.Velocity.x, target.Velocity.z).magnitude;
            if (target.Position.y > _counter.Height + physics.missHeight || speed > physics.missSpeed)
            {
                Said?.Invoke("Missed! It was sliding", false);
                return;
            }
            pizza.AddTopping(h.Ingredient);
        });
    }

    // A pizza resting on the counter top
    private bool OnCounter(LooseItem item)
    {
        Vector2 at = new Vector2(item.Position.x, item.Position.z);
        return item.Item.Kind == ItemKind.Pizza && _counter.Footprint.Contains(at) && item.Position.y >= _counter.Height - CounterSurfaceTolerance;
    }

    private static float CentreGap(Vector2 point, LooseItem item) => Vector2.Distance(new Vector2(item.Position.x, item.Position.z), point);

    // Distance from a point to an item's edge (zero inside it)
    private float EdgeGap(Vector2 point, LooseItem item) => Mathf.Max(0f, CentreGap(point, item) - RadiusOf(item.Item));

    private void BoxIt(KitchenItem pizza)
    {
        int slot = Array.IndexOf(_rackBoxes, null);
        if (slot < 0)
        {
            Said?.Invoke("The rack is full", false);
            return;
        }
        SyncBoxes();
        switch (Orders.TryBox(pizza, _tuning.bakeTime, _tuning.burnTime, out int order))
        {
            case BoxResult.Raw: Said?.Invoke("Raw! Bake it first", false); return;
            case BoxResult.Burnt: Said?.Invoke("Burnt! Throw it away", false); return;
            case BoxResult.NobodyOrdered: Said?.Invoke("Nobody ordered that!", false); return;
        }
        _rackBoxes[slot] = KitchenItem.NewBox(order, pizza.Toppings);
        _rackBoxes[slot].BoxedAt = Time.time;
        Held = null;
        Said?.Invoke(Orders.Orders[order].Recipe.name + " boxed!", true);
    }

    // A pizza goes on the counter in front of the cook, kept wholly on the counter top
    private void PlaceOnCounter(Vector2 cook, KitchenItem pizza)
    {
        Rect r = _counter.Footprint;
        float inset = _tuning.pizzaRadius + 0.04f;
        Vector2 at = new Vector2(Mathf.Clamp(cook.x, r.xMin + inset, r.xMax - inset), Mathf.Clamp(cook.y, r.yMin + inset, r.yMax - inset));
        _loose.Add(new LooseItem(pizza, new Vector3(at.x, _counter.Height, at.y), Vector3.zero));
        Held = null;
    }

    /// <summary>Radius of an item, for what it bumps into and for reaching it.</summary>
    public float RadiusOf(KitchenItem item) =>
        item.Kind == ItemKind.Pizza ? _tuning.pizzaRadius : item.Kind == ItemKind.Box ? _physics.Tuning.boxRadius : _physics.Tuning.ingredientRadius;

    /// <summary>Puts an item into the kitchen as a loose item.</summary>
    public void AddLoose(LooseItem item) => _loose.Add(item);

    /// <summary>Removes a loose item that is gone (ruined).</summary>
    public void RemoveLoose(LooseItem item) => _loose.Remove(item);

    /// <summary>Raises <see cref="Said"/>: a short message for the players, and whether it is good news.</summary>
    public void Say(string text, bool good) => Said?.Invoke(text, good);

    /// <summary>
    /// Takes the last box out of the rack (it fell). Its order shows as on the floor until the box is put back.
    /// Returns false when the rack is empty; otherwise the box and its slot's kitchen-local position.
    /// </summary>
    public bool TakeLastRackBox(out KitchenItem box, out Vector3 slot)
    {
        int last = Array.FindLastIndex(_rackBoxes, b => b != null);
        box = null;
        slot = Vector3.zero;
        if (last < 0) return false;
        box = _rackBoxes[last];
        slot = RackSpot(last);
        _rackBoxes[last] = null;
        return true;
    }

    // Slots of the same pile stand over each other: the same x and z on the rack, within this (m)
    private const float PileTolerance = 0.01f;

    // Where the box in a rack slot is drawn, kitchen-local (2026-12-20): boxes pile from the bottom of their pile, so
    // one taken from the middle lets those above it drop instead of floating. A box sits on the pile's slot with as
    // many slots under it as there are boxes under it.
    private Vector3 RackSpot(int index)
    {
        Transform[] slots = _rack.Slots;
        Vector3 mine = slots[index].localPosition;
        int under = 0;
        for (int j = 0; j < slots.Length; j++)
            if (_rackBoxes[j] != null && j != index && SamePile(slots[j].localPosition, mine) && slots[j].localPosition.y < mine.y) under++;
        for (int j = 0; j < slots.Length; j++)
        {
            Vector3 spot = slots[j].localPosition;
            if (!SamePile(spot, mine)) continue;
            int lower = 0;
            for (int k = 0; k < slots.Length; k++)
                if (SamePile(slots[k].localPosition, mine) && slots[k].localPosition.y < spot.y) lower++;
            if (lower == under) return transform.InverseTransformPoint(slots[j].position);
        }
        return transform.InverseTransformPoint(slots[index].position);
    }

    private static bool SamePile(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) < PileTolerance && Mathf.Abs(a.z - b.z) < PileTolerance;

    /// <summary>
    /// Hands a customer their pizza (stories 008, 018 and 034): the oldest box of the open order's pizza leaves the rack,
    /// from whichever slot it stands in, and the order is delivered, which opens a new one in its row. <paramref name="cold"/>
    /// is how cold that box was. Nothing changes when the rack is empty or holds only other pizzas.
    /// </summary>
    public HandOver TryDeliver(int orderIndex, out float cold)
    {
        cold = 0f;
        Recipe recipe = Orders.Orders[orderIndex].Recipe;
        int slot = OldestInRack(recipe);
        if (slot < 0) return BoxesInRack == 0 ? HandOver.EmptyRack : HandOver.WrongPizza;
        cold = ColdShareOf(_rackBoxes[slot]);
        _rackBoxes[slot] = null;
        Orders.Deliver(orderIndex);
        SyncBoxes();
        return HandOver.Delivered;
    }

    /// <summary>Knocks what the cook holds out of their hands: it flies ahead of the cook as a loose item.</summary>
    public void DropHeld()
    {
        if (Held == null) return;
        KitchenPhysicsTuning t = _physics.Tuning;
        Vector2 at = _cook.Position + _cook.Facing * t.dropAhead;
        at = new Vector2(Mathf.Clamp(at.x, _floor.xMin + t.dropInset, _floor.xMax - t.dropInset),
            Mathf.Clamp(at.y, _floor.yMin + t.dropInset, _floor.yMax - t.dropInset));
        Vector2 velocity = _cook.Velocity + _cook.Facing * t.knockPush;
        _loose.Add(new LooseItem(Held, new Vector3(at.x, _cook.Height + t.dropHeight, at.y), new Vector3(velocity.x, t.knockLift, velocity.y)) { Knocked = true });
        Held = null;
        HeldDropped?.Invoke();
        Said?.Invoke("Whoa!", false);
    }

    /// <summary>Empties the cook's hands of something that is gone for good and returns it.</summary>
    public KitchenItem LoseHeld()
    {
        KitchenItem lost = Held;
        Held = null;
        if (lost != null) HeldDropped?.Invoke();
        return lost;
    }

    private static string NameOf(KitchenItem item) =>
        item.Kind == ItemKind.Pizza ? "Pizza" : item.Kind == ItemKind.Box ? "Box" : item.Ingredient.displayName;

    private bool Near(Vector2 cook, KitchenStation station) => Gap(cook, station) < _tuning.reach;

    // Distance from a point (the cook's centre or aim point) to a station's footprint
    private static float Gap(Vector2 point, KitchenStation station)
    {
        Rect r = station.Footprint;
        Vector2 closest = new Vector2(Mathf.Clamp(point.x, r.xMin, r.xMax), Mathf.Clamp(point.y, r.yMin, r.yMax));
        return Vector2.Distance(point, closest);
    }

    // Story 020: each machine within reach that has something to do with what the cook holds (a prompt that only
    // explains counts too) competes like any station. One action is picked, so two machines side by side never fight
    // over the button.
    private void OfferMachines(ref Pick pick, Vector2 cook, Vector2 aim, KitchenItem held)
    {
        for (int i = 0; i < _machines.Length; i++)
        {
            KitchenMachine machine = _machines[i];
            if (!Near(cook, machine.Station)) continue;
            float gap = Gap(aim, machine.Station);
            if (!pick.Beats(gap)) continue;
            KitchenAction? offer = machine.Offer(held);
            if (offer != null) pick.Take(gap, offer, machine.transform);
        }
    }

    // ---- What a machine may do with the kitchen (IKitchenHost, story 020) ----

    KitchenPhysicsTuning IKitchenHost.PhysicsTuning => _physics.Tuning;

    void IKitchenHost.PutInHands(KitchenItem item) => Held = item;

    void IKitchenHost.Lose(KitchenItem item, Vector3 from) => _physics.Lose(item, from);

    KitchenItem IKitchenHost.TakeFromHands()
    {
        KitchenItem item = Held;
        Held = null;
        return item;
    }

    // ---- Visuals: one plain prefab instance per item, placed where the item is ----

    private void SyncVisuals()
    {
        _live.Clear();
        if (Held != null)
        {
            // Story 013: with a cook character (HandAnchor_R) the item sits in the right hand; otherwise ahead of the cook as before
            if (_character != null && _character.TryGetHeldPosition(out Vector3 hand))
                Show(Held, transform.InverseTransformPoint(hand));
            else
            {
                Vector2 at = _cook.Position + _cook.Facing * _carryAhead;
                Show(Held, new Vector3(at.x, _cook.Height + _carryHeight, at.y));
            }
        }
        foreach (LooseItem lying in _loose) Show(lying.Item, lying.Position);
        foreach (LostFood.Piece lost in _physics.Lost.Pieces)
        {
            Transform visual = Show(lost.Item, lost.Position);
            visual.localRotation = lost.Rotation;
            visual.localScale = Vector3.one * lost.Scale;
        }
        foreach (KitchenMachine machine in _machines)
            if (machine.Holding != null) Show(machine.Holding, machine.HoldPoint);
        for (int i = 0; i < _rackBoxes.Length; i++)
            if (_rackBoxes[i] != null) Show(_rackBoxes[i], RackSpot(i));

        foreach (KitchenItem gone in _visuals.Keys.Where(k => !_live.Contains(k)).ToList())
        {
            _boxLooks.Remove(_visuals[gone]);
            _toppingsShown.Remove(_visuals[gone]);
            Destroy(_visuals[gone].gameObject);
            _visuals.Remove(gone);
        }
    }

    private Transform Show(KitchenItem item, Vector3 localPosition)
    {
        _live.Add(item);
        if (!_visuals.TryGetValue(item, out Transform visual))
        {
            GameObject prefab = item.Kind == ItemKind.Pizza ? _pizzaPrefab : item.Kind == ItemKind.Box ? _boxPrefab : item.Ingredient.looseLook;
            visual = Instantiate(prefab, transform).transform;
            _visuals.Add(item, visual);
            if (item.Kind == ItemKind.Ingredient) Tint(visual.GetComponentsInChildren<Renderer>(), item.Ingredient.color);
        }
        visual.localPosition = localPosition;
        visual.localRotation = Quaternion.identity;
        if (item.Kind == ItemKind.Box) TintBox(visual, ColdShareOf(item));
        if (item.Kind != ItemKind.Pizza) return visual;

        PizzaStage stage = item.StageFor(_tuning.bakeTime, _tuning.burnTime);
        Transform pizzaBase = visual.Find("Base");
        if (pizzaBase != null)
            Tint(pizzaBase.GetComponentsInChildren<Renderer>(), stage == PizzaStage.Burnt ? _burntColor : stage == PizzaStage.Baked ? _bakedColor : _rawColor);
        // Story 020: each topping's own look is placed on the pizza once, when it is added (toppings are never taken off)
        _toppingsShown.TryGetValue(visual, out int shown);
        for (int i = shown; i < item.Toppings.Count; i++)
            if (item.Toppings[i].pizzaLook != null) Instantiate(item.Toppings[i].pizzaLook, visual, false);
        _toppingsShown[visual] = item.Toppings.Count;
        return visual;
    }

    // A box turns from its own colour toward the cold colour as it cools (story 034); its label keeps its look
    private void TintBox(Transform visual, float cold)
    {
        if (!_boxLooks.TryGetValue(visual, out (Renderer Body, int Step) look))
        {
            Transform body = visual.Find("Box");
            look = (body != null ? body.GetComponent<Renderer>() : null, 0);
            _boxLooks[visual] = look;
        }
        int step = Mathf.RoundToInt(Mathf.Clamp01(cold) * ColdSteps);
        if (look.Body == null || step == look.Step) return;
        if (_boxColor == null) _boxColor = look.Body.sharedMaterial.HasProperty(BaseColor) ? look.Body.sharedMaterial.GetColor(BaseColor) : Color.white;
        _block.SetColor(BaseColor, Color.Lerp(_boxColor.Value, _coldBoxColor, (float)step / ColdSteps));
        look.Body.SetPropertyBlock(_block);
        _boxLooks[visual] = (look.Body, step);
    }

    private void Tint(Renderer[] renderers, Color color)
    {
        _block.SetColor(BaseColor, color);
        foreach (Renderer r in renderers) r.SetPropertyBlock(_block);
    }
}
