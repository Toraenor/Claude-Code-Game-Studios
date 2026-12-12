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

/// <summary>
/// The truck kitchen: its stations, what is on the counter, in the oven, in the rack and in the cook's
/// hands, and the orders. Lives under the truck body, so everything in it is placed in kitchen-local
/// metres (x right, z towards the cab). Decides what the cook's act button does (ported from plan()
/// and boxIt() of prototypes/pizza-rush-2/index.html) and keeps the item visuals in place.
/// Implements story-003 (design/game-brief.md, MVP feature 5). Nothing moves on its own here: items
/// sliding and spilling with the truck is story 005.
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
    [Tooltip("Height (m) of a carried item above the floor, and how far ahead of the cook it is held.")]
    [SerializeField] private float _carryHeight = 0.85f;
    [SerializeField] private float _carryAhead = 0.35f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private CookController _cook;
    private KitchenStation[] _bins;
    private KitchenStation _counter;
    private KitchenStation _oven;
    private KitchenStation _trash;
    private KitchenStation _rack;
    private KitchenStation[] _stations;

    private readonly List<(KitchenItem item, Vector2 at)> _onCounter = new List<(KitchenItem, Vector2)>();
    private KitchenItem[] _rackBoxes;
    private readonly Dictionary<KitchenItem, Transform> _visuals = new Dictionary<KitchenItem, Transform>();
    private readonly HashSet<KitchenItem> _live = new HashSet<KitchenItem>();
    private MaterialPropertyBlock _block;

    /// <summary>The kitchen's tuning values.</summary>
    public KitchenTuning Tuning => _tuning;
    /// <summary>The orders of this run, fixed at the start.</summary>
    public OrderList Orders { get; private set; }
    /// <summary>The oven's slot and timing.</summary>
    public OvenSlot Oven { get; private set; }
    /// <summary>The oven station (for labels over it).</summary>
    public KitchenStation OvenStation => _oven;
    /// <summary>What the cook is carrying, or null.</summary>
    public KitchenItem Held { get; private set; }

    /// <summary>Raised with a short message for the players and whether it is good news.</summary>
    public event Action<string, bool> Said;

    private void Awake()
    {
        _cook = GetComponentInChildren<CookController>();
        _stations = GetComponentsInChildren<KitchenStation>();
        _bins = _stations.Where(s => s.Kind == StationKind.Bin).ToArray();
        _counter = _stations.FirstOrDefault(s => s.Kind == StationKind.Counter);
        _oven = _stations.FirstOrDefault(s => s.Kind == StationKind.Oven);
        _trash = _stations.FirstOrDefault(s => s.Kind == StationKind.Trash);
        _rack = _stations.FirstOrDefault(s => s.Kind == StationKind.Rack);
        if (_tuning == null || _ingredientPrefab == null || _pizzaPrefab == null || _boxPrefab == null || _cook == null
            || _bins.Length == 0 || _counter == null || _oven == null || _trash == null || _rack == null || _rack.Slots == null
            || _ingredientColors.Length < Enum.GetValues(typeof(Ingredient)).Length)
        {
            Debug.LogError("Kitchen: tuning, item prefabs, ingredient colours, the cook or a station is missing. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
            return;
        }
        Orders = new OrderList(_tuning.recipes, _tuning.orderCount, _tuning.orderSeed);
        Oven = new OvenSlot(_tuning.bakeTime, _tuning.burnTime);
        _rackBoxes = new KitchenItem[_rack.Slots.Length];
        _block = new MaterialPropertyBlock();
    }

    private void Update() => Oven.Tick(Time.deltaTime);

    private void LateUpdate() => SyncVisuals();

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
            int onCounter = NearestOnCounter(cook, _tuning.reach + _tuning.pizzaRadius);
            if (onCounter >= 0)
                return new KitchenAction("Pick up Pizza", () =>
                {
                    Held = _onCounter[onCounter].item;
                    _onCounter.RemoveAt(onCounter);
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
                if (h.Kind == ItemKind.Box) Orders.Unbox(h.Order);
                Held = null;
            });

        if (h.Kind == ItemKind.Box)
        {
            int free = Array.IndexOf(_rackBoxes, null);
            if (free >= 0 && Near(cook, _rack))
                return new KitchenAction("Put back in the rack", () =>
                {
                    _rackBoxes[free] = h;
                    Held = null;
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
        int target = NearestOnCounter(cook, _tuning.counterPizzaReach);
        if (target >= 0)
        {
            KitchenItem pizza = _onCounter[target].item;
            if (pizza.HasTopping(h.Ingredient)) return new KitchenAction("Already has " + h.Ingredient);
            if (pizza.CookSeconds > _tuning.toppingCookLimit) return new KitchenAction("Too late, it is baked");
            return new KitchenAction("Add " + h.Ingredient, () =>
            {
                pizza.AddTopping(h.Ingredient);
                Held = null;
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
        switch (Orders.TryBox(pizza, _tuning.bakeTime, _tuning.burnTime, out int order))
        {
            case BoxResult.Raw: Said?.Invoke("Raw! Bake it first", false); return;
            case BoxResult.Burnt: Said?.Invoke("Burnt! Throw it away", false); return;
            case BoxResult.NobodyOrdered: Said?.Invoke("Nobody ordered that!", false); return;
        }
        _rackBoxes[slot] = KitchenItem.NewBox(order, pizza.Toppings);
        Held = null;
        Said?.Invoke(Orders.Orders[order].Recipe.name + " boxed!", true);
    }

    // A pizza goes on the counter in front of the cook, kept wholly on the counter top
    private void PlaceOnCounter(Vector2 cook, KitchenItem pizza)
    {
        Rect r = _counter.Footprint;
        float inset = _tuning.pizzaRadius + 0.04f;
        Vector2 at = new Vector2(Mathf.Clamp(cook.x, r.xMin + inset, r.xMax - inset), Mathf.Clamp(cook.y, r.yMin + inset, r.yMax - inset));
        _onCounter.Add((pizza, at));
        Held = null;
    }

    private int NearestOnCounter(Vector2 cook, float within)
    {
        int best = -1;
        float bestDistance = within;
        for (int i = 0; i < _onCounter.Count; i++)
        {
            float d = Vector2.Distance(_onCounter[i].at, cook);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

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
            Vector2 at = _cook.Position + _cook.Facing * _carryAhead;
            Show(Held, new Vector3(at.x, _carryHeight, at.y));
        }
        foreach ((KitchenItem item, Vector2 at) in _onCounter) Show(item, new Vector3(at.x, _counter.Height, at.y));
        if (!Oven.IsEmpty)
        {
            Vector3 c = _oven.transform.localPosition;
            Show(Oven.Pizza, new Vector3(c.x, _oven.Height, c.z));
        }
        for (int i = 0; i < _rackBoxes.Length; i++)
            if (_rackBoxes[i] != null) Show(_rackBoxes[i], transform.InverseTransformPoint(_rack.Slots[i].position));

        foreach (KitchenItem gone in _visuals.Keys.Where(k => !_live.Contains(k)).ToList())
        {
            Destroy(_visuals[gone].gameObject);
            _visuals.Remove(gone);
        }
    }

    private void Show(KitchenItem item, Vector3 localPosition)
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
        if (item.Kind != ItemKind.Pizza) return;

        PizzaStage stage = item.StageFor(_tuning.bakeTime, _tuning.burnTime);
        Transform pizzaBase = visual.Find("Base");
        if (pizzaBase != null)
            Tint(pizzaBase.GetComponentsInChildren<Renderer>(), stage == PizzaStage.Burnt ? _burntColor : stage == PizzaStage.Baked ? _bakedColor : _rawColor);
        foreach (Ingredient topping in Enum.GetValues(typeof(Ingredient)))
        {
            Transform part = visual.Find(topping.ToString());
            if (part != null) part.gameObject.SetActive(item.HasTopping(topping));
        }
    }

    private void Tint(Renderer[] renderers, Color color)
    {
        _block.SetColor(BaseColor, color);
        foreach (Renderer r in renderers) r.SetPropertyBlock(_block);
    }
}
