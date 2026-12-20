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

    /// <summary>Creates an action; leave <paramref name="run"/> null for a prompt that does nothing.</summary>
    public KitchenAction(string label, Action run = null)
    {
        Label = label;
        Run = run;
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
public class Kitchen : MonoBehaviour
{
    [SerializeField] private KitchenTuning _tuning;
    [Tooltip("The walkable floor in kitchen-local metres: x, z (as y), width, depth.")]
    [SerializeField] private Rect _floor = new Rect(-1.12f, -3.05f, 2.24f, 4.5f);

    [Header("Item visuals (plain prefabs)")]
    [SerializeField] private GameObject _ingredientPrefab;
    [Tooltip("Has a 'Base' child and one child per topping, named after the ingredient.")]
    [SerializeField] private GameObject _pizzaPrefab;
    [SerializeField] private GameObject _boxPrefab;
    [Tooltip("One per ingredient, in the order of the Ingredient enum.")]
    [SerializeField] private Color[] _ingredientColors =
    {
        new Color(0.93f, 0.85f, 0.66f), new Color(0.78f, 0.13f, 0.17f), new Color(0.97f, 0.79f, 0.28f),
        new Color(0.63f, 0.11f, 0.11f), new Color(0.61f, 0.42f, 0.27f),
    };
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
    private KitchenStation _oven;
    private KitchenStation _trash;
    private KitchenStation _rack;
    private KitchenStation[] _stations;

    private readonly List<LooseItem> _loose = new List<LooseItem>();
    private KitchenPhysics _physics;
    private KitchenItem[] _rackBoxes;
    private readonly Dictionary<KitchenItem, Transform> _visuals = new Dictionary<KitchenItem, Transform>();
    private readonly HashSet<KitchenItem> _live = new HashSet<KitchenItem>();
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
    /// <summary>The oven's slot and timing.</summary>
    public OvenSlot Oven { get; private set; }
    /// <summary>The oven station (for labels over it).</summary>
    public KitchenStation OvenStation => _oven;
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
        _cook = GetComponentInChildren<CookController>();
        _character = _cook != null ? _cook.GetComponent<CookCharacter>() : null;   // optional (story 013)
        _stations = GetComponentsInChildren<KitchenStation>();
        _bins = _stations.Where(s => s.Kind == StationKind.Bin).ToArray();
        _counter = _stations.FirstOrDefault(s => s.Kind == StationKind.Counter);
        _oven = _stations.FirstOrDefault(s => s.Kind == StationKind.Oven);
        _trash = _stations.FirstOrDefault(s => s.Kind == StationKind.Trash);
        _rack = _stations.FirstOrDefault(s => s.Kind == StationKind.Rack);
        _physics = GetComponent<KitchenPhysics>();
        if (_tuning == null || _physics == null || _physics.Tuning == null || _ingredientPrefab == null || _pizzaPrefab == null || _boxPrefab == null || _cook == null
            || _bins.Length == 0 || _counter == null || _oven == null || _trash == null || _rack == null || _rack.Slots == null
            || _ingredientColors.Length < Enum.GetValues(typeof(Ingredient)).Length)
        {
            Debug.LogError("Kitchen: tuning, KitchenPhysics (with its tuning), item prefabs, ingredient colours, the cook or a station is missing. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
            return;
        }
        Orders = new OrderList(_tuning.recipes, _tuning.openOrders, _tuning.maxSameRecipe, _tuning.orderSeed);
        Oven = new OvenSlot(_tuning.bakeTime, _tuning.burnTime);
        _rackBoxes = new KitchenItem[_rack.Slots.Length];
        _block = new MaterialPropertyBlock();
    }

    private void Update() => Oven.Tick(Time.deltaTime);

    private void LateUpdate()
    {
        _physics.TickLost(Time.deltaTime);
        SyncBoxes();
        SyncVisuals();
    }

    private IEnumerable<IReadOnlyList<Ingredient>> RackToppings() => _rackBoxes.Where(b => b != null).Select(b => b.Toppings);

    /// <summary>
    /// Tells the orders where the boxes are, so the board shows BOXED (in the rack or the cook's hands) and FLOOR! (lying
    /// about) for the right orders (story 018). Run every frame and after anything that moves a box.
    /// </summary>
    public void SyncBoxes()
    {
        if (Orders == null) return;
        IEnumerable<IReadOnlyList<Ingredient>> kept = RackToppings();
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

    /// <summary>What the act button does for a cook standing at <paramref name="cook"/> (kitchen-local x, z), or null for nothing.</summary>
    public KitchenAction? Plan(Vector2 cook)
    {
        KitchenItem h = Held;
        if (h == null)
        {
            if (!Oven.IsEmpty && Near(cook, _oven))
                return new KitchenAction("Take pizza off the oven", () => Held = Oven.Take());
            LooseItem lying = NearestLoose(cook);
            if (lying != null)
                return new KitchenAction("Pick up " + NameOf(lying.Item), () =>
                {
                    Held = lying.Item;
                    _loose.Remove(lying);
                });
            int lastBox = Array.FindLastIndex(_rackBoxes, b => b != null);
            if (lastBox >= 0 && Near(cook, _rack))
                return new KitchenAction("Take a box out", () =>
                {
                    Held = _rackBoxes[lastBox];
                    _rackBoxes[lastBox] = null;
                });
            foreach (KitchenStation bin in _bins)
                if (Near(cook, bin))
                {
                    Ingredient kind = bin.Ingredient;
                    return new KitchenAction("Take " + kind, () => Held = KitchenItem.FromBin(kind));
                }
            return null;
        }

        if (Near(cook, _trash))
            return new KitchenAction("Throw away", () =>
            {
                Held = null;
                SyncBoxes();
            });

        if (h.Kind == ItemKind.Box)
        {
            int free = Array.IndexOf(_rackBoxes, null);
            if (free >= 0 && Near(cook, _rack))
                return new KitchenAction("Put back in the rack", () =>
                {
                    _rackBoxes[free] = h;
                    Held = null;
                    SyncBoxes();
                });
            return new KitchenAction("Take it to the rack or the trash");
        }

        if (h.Kind == ItemKind.Pizza)
        {
            if (Near(cook, _oven))
                return Oven.IsEmpty ? new KitchenAction("Bake it", () => { Oven.Put(h); Held = null; }) : new KitchenAction("Oven is busy");
            if (Near(cook, _rack)) return new KitchenAction("Box it", () => BoxIt(h));
            if (Near(cook, _counter)) return new KitchenAction("Put on counter", () => PlaceOnCounter(cook, h));
            return new KitchenAction("Carry it to the counter");
        }

        // A raw ingredient
        bool nearOwnBin = _bins.Any(b => b.Ingredient == h.Ingredient && Near(cook, b));
        if (h.Ingredient == Ingredient.Dough)
        {
            if (Near(cook, _counter)) return new KitchenAction("Roll out the dough", () => PlaceOnCounter(cook, KitchenItem.NewBase()));
            if (nearOwnBin) return new KitchenAction("Put it back", () => Held = null);
            return new KitchenAction("Take the dough to the counter");
        }
        LooseItem target = NearestOnCounter(cook, _tuning.counterPizzaReach);
        if (target != null)
        {
            KitchenItem pizza = target.Item;
            if (pizza.HasTopping(h.Ingredient)) return new KitchenAction("Already has " + h.Ingredient);
            if (pizza.CookSeconds > _tuning.toppingCookLimit) return new KitchenAction("Too late, it is baked");
            return new KitchenAction("Add " + h.Ingredient, () =>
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
        if (nearOwnBin) return new KitchenAction("Put it back", () => Held = null);
        return new KitchenAction("Put it on a pizza on the counter");
    }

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
        _rackBoxes[last] = null;
        slot = transform.InverseTransformPoint(_rack.Slots[last].position);
        return true;
    }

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

    // The loose item nearest to the cook within reach of its edge, whatever it is and wherever it lies
    private LooseItem NearestLoose(Vector2 cook)
    {
        LooseItem best = null;
        float bestDistance = _tuning.reach;
        foreach (LooseItem item in _loose)
        {
            float d = Vector2.Distance(new Vector2(item.Position.x, item.Position.z), cook) - RadiusOf(item.Item);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = item;
            }
        }
        return best;
    }

    // The nearest pizza resting on the counter top within the given distance of the cook's centre
    private LooseItem NearestOnCounter(Vector2 cook, float within)
    {
        LooseItem best = null;
        float bestDistance = within;
        foreach (LooseItem item in _loose)
        {
            Vector2 at = new Vector2(item.Position.x, item.Position.z);
            if (item.Item.Kind != ItemKind.Pizza || !_counter.Footprint.Contains(at) || item.Position.y < _counter.Height - CounterSurfaceTolerance) continue;
            float d = Vector2.Distance(at, cook);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = item;
            }
        }
        return best;
    }

    private static string NameOf(KitchenItem item) =>
        item.Kind == ItemKind.Pizza ? "Pizza" : item.Kind == ItemKind.Box ? "Box" : item.Ingredient.ToString();

    private bool Near(Vector2 cook, KitchenStation station)
    {
        Rect r = station.Footprint;
        Vector2 closest = new Vector2(Mathf.Clamp(cook.x, r.xMin, r.xMax), Mathf.Clamp(cook.y, r.yMin, r.yMax));
        return Vector2.Distance(cook, closest) < _tuning.reach;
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
        if (!Oven.IsEmpty)
        {
            Vector3 c = _oven.transform.localPosition;
            Show(Oven.Pizza, new Vector3(c.x, _oven.Height, c.z));
        }
        for (int i = 0; i < _rackBoxes.Length; i++)
            if (_rackBoxes[i] != null) Show(_rackBoxes[i], transform.InverseTransformPoint(_rack.Slots[i].position));

        foreach (KitchenItem gone in _visuals.Keys.Where(k => !_live.Contains(k)).ToList())
        {
            _boxLooks.Remove(_visuals[gone]);
            Destroy(_visuals[gone].gameObject);
            _visuals.Remove(gone);
        }
    }

    private Transform Show(KitchenItem item, Vector3 localPosition)
    {
        _live.Add(item);
        if (!_visuals.TryGetValue(item, out Transform visual))
        {
            GameObject prefab = item.Kind == ItemKind.Pizza ? _pizzaPrefab : item.Kind == ItemKind.Box ? _boxPrefab : _ingredientPrefab;
            visual = Instantiate(prefab, transform).transform;
            _visuals.Add(item, visual);
            if (item.Kind == ItemKind.Ingredient) Tint(visual.GetComponentsInChildren<Renderer>(), _ingredientColors[(int)item.Ingredient]);
        }
        visual.localPosition = localPosition;
        visual.localRotation = Quaternion.identity;
        if (item.Kind == ItemKind.Box) TintBox(visual, ColdShareOf(item));
        if (item.Kind != ItemKind.Pizza) return visual;

        PizzaStage stage = item.StageFor(_tuning.bakeTime, _tuning.burnTime);
        Transform pizzaBase = visual.Find("Base");
        if (pizzaBase != null)
            Tint(pizzaBase.GetComponentsInChildren<Renderer>(), stage == PizzaStage.Burnt ? _burntColor : stage == PizzaStage.Baked ? _bakedColor : _rawColor);
        foreach (Ingredient topping in Enum.GetValues(typeof(Ingredient)))
        {
            Transform part = visual.Find(topping.ToString());
            if (part != null) part.gameObject.SetActive(item.HasTopping(topping));
        }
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
