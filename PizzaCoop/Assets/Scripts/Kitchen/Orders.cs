using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>What a bin holds, and what a topping can be. Dough is the base, never a topping.</summary>
public enum Ingredient { Dough, Sauce, Cheese, Pepperoni, Mushrooms }

/// <summary>
/// A pizza recipe: a name and its toppings (dough is implied). Plain data, edited in KitchenTuning.
/// Implements story-003 (design/game-brief.md, MVP feature 5); the four recipes are those of
/// RECIPES in prototypes/pizza-rush-2/index.html.
/// </summary>
[Serializable]
public class Recipe
{
    /// <summary>Name shown on the order board.</summary>
    public string name;
    /// <summary>The toppings this pizza needs, each once.</summary>
    public Ingredient[] toppings;

    /// <summary>True when the given toppings are exactly this recipe's toppings (order does not matter).</summary>
    public bool Matches(IReadOnlyList<Ingredient> other)
    {
        // A plain loop: it runs for every rack box and board row each frame, so it must not allocate
        if (other.Count != toppings.Length) return false;
        foreach (Ingredient t in toppings)
        {
            bool found = false;
            for (int i = 0; i < other.Count && !found; i++) found = other[i] == t;
            if (!found) return false;
        }
        return true;
    }
}

/// <summary>
/// Where an order stands: to do, boxed (a box of its pizza is in the rack or the cook's hands), on the floor (the only box
/// of its pizza lies on the floor), delivered, or lost (the customer gave up waiting, story 018).
/// </summary>
public enum OrderStatus { ToDo, Boxed, Spilled, Delivered, Lost }

/// <summary>One line of the order board: what one customer ordered.</summary>
public class Order
{
    /// <summary>What was ordered.</summary>
    public Recipe Recipe { get; }
    /// <summary>Where the order stands.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.ToDo;

    /// <summary>Creates a to-do order.</summary>
    public Order(Recipe recipe) { Recipe = recipe; }
}

/// <summary>Outcome of trying to box a pizza.</summary>
public enum BoxResult { Boxed, Raw, Burnt, NobodyOrdered }

/// <summary>
/// The orders of a shift. A fixed number is open at any time, one per row of the board (and, in the city, one per waiting
/// customer): delivering or losing one opens a new one in the same row (story 018). A box is not tied to an order: it
/// counts for any open order of the same pizza, so the states BOXED and FLOOR! are worked out from where the boxes are
/// (<see cref="SyncBoxes"/>), and a box made for a lost order serves the next customer who wants that pizza.
/// Plain C#, no engine types (ported from the order set-up and boxIt() of the reference build).
/// </summary>
public class OrderList
{
    private readonly List<Order> _orders = new List<Order>();
    private readonly List<int> _open = new List<int>();
    private readonly IReadOnlyList<Recipe> _recipes;
    private readonly int _maxSameRecipe;
    private readonly Random _rng;

    /// <summary>Every order of the shift so far, delivered and lost ones included, oldest first.</summary>
    public IReadOnlyList<Order> Orders => _orders;

    /// <summary>The open orders as indexes into <see cref="Orders"/>, one per row of the board.</summary>
    public IReadOnlyList<int> Open => _open;

    /// <summary>Pizzas boxed during the shift.</summary>
    public int BoxedCount { get; private set; }

    /// <summary>Raised whenever an order changes status or a new one opens.</summary>
    public event Action Changed;

    /// <summary>True when every open order is boxed.</summary>
    public bool AllBoxed => _open.Count > 0 && _open.All(i => _orders[i].Status == OrderStatus.Boxed);

    /// <summary>
    /// Opens <paramref name="open"/> orders: each recipe once while there are recipes left, the rest at random, then
    /// shuffled. At most <paramref name="maxSameRecipe"/> open orders share a recipe, unless the menu is too short for
    /// that. The same seed and the same deliveries and losses give the same orders.
    /// </summary>
    public OrderList(IReadOnlyList<Recipe> recipes, int open, int maxSameRecipe, int seed)
    {
        _recipes = recipes;
        _maxSameRecipe = maxSameRecipe;
        _rng = new Random(seed);
        List<Recipe> pick = new List<Recipe>();
        for (int i = 0; i < open; i++) pick.Add(i < recipes.Count ? recipes[i] : Draw(pick));
        for (int i = pick.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (pick[i], pick[j]) = (pick[j], pick[i]);
        }
        foreach (Recipe recipe in pick)
        {
            _open.Add(_orders.Count);
            _orders.Add(new Order(recipe));
        }
    }

    // A random recipe that is not already open too many times; any recipe when all of them are
    private Recipe Draw(IReadOnlyList<Recipe> open)
    {
        List<Recipe> fits = _recipes.Where(r => open.Count(o => o == r) < _maxSameRecipe).ToList();
        return fits.Count > 0 ? fits[_rng.Next(fits.Count)] : _recipes[_rng.Next(_recipes.Count)];
    }

    /// <summary>
    /// Tries to box a pizza. A raw or burnt pizza, or one no open to-do order wants, is refused and nothing changes;
    /// otherwise the first open to-do order with the same toppings becomes boxed and its index is returned.
    /// </summary>
    public BoxResult TryBox(KitchenItem pizza, float bakeTime, float burnTime, out int orderIndex)
    {
        orderIndex = -1;
        PizzaStage stage = pizza.StageFor(bakeTime, burnTime);
        if (stage == PizzaStage.Raw) return BoxResult.Raw;
        if (stage == PizzaStage.Burnt) return BoxResult.Burnt;
        foreach (int i in _open)
            if (_orders[i].Status == OrderStatus.ToDo && _orders[i].Recipe.Matches(pizza.Toppings))
            {
                orderIndex = i;
                break;
            }
        if (orderIndex < 0) return BoxResult.NobodyOrdered;
        _orders[orderIndex].Status = OrderStatus.Boxed;
        BoxedCount++;
        Changed?.Invoke();
        return BoxResult.Boxed;
    }

    /// <summary>
    /// Works out BOXED and FLOOR! from the boxes in the kitchen: each box in <paramref name="kept"/> (the rack, the cook's
    /// hands) makes the first open order of its pizza still to do BOXED; then each box in <paramref name="onFloor"/> does the
    /// same with FLOOR!. Open orders no box covers are TO DO. Raises <see cref="Changed"/> only when a state changed.
    /// </summary>
    public void SyncBoxes(IEnumerable<IReadOnlyList<Ingredient>> kept, IEnumerable<IReadOnlyList<Ingredient>> onFloor)
    {
        OrderStatus[] next = new OrderStatus[_open.Count];
        Assign(next, kept, OrderStatus.Boxed);
        Assign(next, onFloor, OrderStatus.Spilled);
        bool changed = false;
        for (int row = 0; row < _open.Count; row++)
        {
            Order order = _orders[_open[row]];
            if (order.Status == next[row]) continue;
            order.Status = next[row];
            changed = true;
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>How many open orders the given boxes cover, each box covering one order of its pizza.</summary>
    public int CoveredBy(IEnumerable<IReadOnlyList<Ingredient>> boxes)
    {
        OrderStatus[] next = new OrderStatus[_open.Count];
        Assign(next, boxes, OrderStatus.Boxed);
        return next.Count(s => s == OrderStatus.Boxed);
    }

    private void Assign(OrderStatus[] rows, IEnumerable<IReadOnlyList<Ingredient>> boxes, OrderStatus status)
    {
        foreach (IReadOnlyList<Ingredient> box in boxes)
            for (int row = 0; row < rows.Length; row++)
                if (rows[row] == OrderStatus.ToDo && _orders[_open[row]].Recipe.Matches(box))
                {
                    rows[row] = status;
                    break;
                }
    }

    /// <summary>
    /// Marks an open order delivered: a box of its pizza left the rack for its customer (stories 008 and 018). It leaves
    /// the board and a new order takes its row.
    /// </summary>
    public void Deliver(int orderIndex) => Close(orderIndex, OrderStatus.Delivered);

    /// <summary>Marks an open order lost: its customer gave up waiting (story 018). A new order takes its row.</summary>
    public void Lose(int orderIndex) => Close(orderIndex, OrderStatus.Lost);

    private void Close(int orderIndex, OrderStatus status)
    {
        int row = _open.IndexOf(orderIndex);
        if (row < 0) throw new ArgumentException("Order " + orderIndex + " is not open.", nameof(orderIndex));
        _orders[orderIndex].Status = status;
        _open.RemoveAt(row);
        Order next = new Order(Draw(_open.Select(i => _orders[i].Recipe).ToList()));
        _open.Insert(row, _orders.Count);
        _orders.Add(next);
        Changed?.Invoke();
    }
}
