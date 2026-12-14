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
    public bool Matches(IReadOnlyList<Ingredient> other) =>
        other.Count == toppings.Length && toppings.All(t => other.Contains(t));
}

/// <summary>Where an order stands: to do, boxed (in the rack, or in the cook's hands), its box is on the floor, or delivered (story 008).</summary>
public enum OrderStatus { ToDo, Boxed, Spilled, Delivered }

/// <summary>One line of the order board.</summary>
public class Order
{
    /// <summary>What was ordered.</summary>
    public Recipe Recipe { get; }
    /// <summary>To do, or boxed in the delivery rack.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.ToDo;

    /// <summary>Creates a to-do order.</summary>
    public Order(Recipe recipe) { Recipe = recipe; }
}

/// <summary>Outcome of trying to box a pizza.</summary>
public enum BoxResult { Boxed, Raw, Burnt, NobodyOrdered }

/// <summary>
/// The orders of a run, fixed at the start, and the matching of boxed pizzas to them.
/// Plain C#, no engine types (ported from the order set-up and boxIt() of the reference build).
/// </summary>
public class OrderList
{
    private readonly List<Order> _orders = new List<Order>();

    /// <summary>The orders, in board order.</summary>
    public IReadOnlyList<Order> Orders => _orders;

    /// <summary>Raised whenever an order changes status.</summary>
    public event Action Changed;

    /// <summary>True when there is at least one order and every one is boxed.</summary>
    public bool AllBoxed => _orders.Count > 0 && _orders.All(o => o.Status == OrderStatus.Boxed);

    /// <summary>
    /// Picks <paramref name="count"/> orders: each recipe once (in recipe order) while there are
    /// recipes left, the rest at random, then shuffled. The same seed gives the same board.
    /// </summary>
    public OrderList(IReadOnlyList<Recipe> recipes, int count, int seed)
    {
        Random rng = new Random(seed);
        List<int> pick = new List<int>();
        for (int i = 0; i < count; i++) pick.Add(i < recipes.Count ? i : rng.Next(recipes.Count));
        for (int i = pick.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (pick[i], pick[j]) = (pick[j], pick[i]);
        }
        foreach (int p in pick) _orders.Add(new Order(recipes[p]));
    }

    /// <summary>
    /// Tries to box a pizza. A raw or burnt pizza, or one nobody ordered, is refused and nothing changes;
    /// otherwise the first to-do order with the same toppings becomes boxed and its index is returned.
    /// </summary>
    public BoxResult TryBox(KitchenItem pizza, float bakeTime, float burnTime, out int orderIndex)
    {
        orderIndex = -1;
        PizzaStage stage = pizza.StageFor(bakeTime, burnTime);
        if (stage == PizzaStage.Raw) return BoxResult.Raw;
        if (stage == PizzaStage.Burnt) return BoxResult.Burnt;
        orderIndex = _orders.FindIndex(o => o.Status == OrderStatus.ToDo && o.Recipe.Matches(pizza.Toppings));
        if (orderIndex < 0) return BoxResult.NobodyOrdered;
        _orders[orderIndex].Status = OrderStatus.Boxed;
        Changed?.Invoke();
        return BoxResult.Boxed;
    }

    /// <summary>Marks an order's box as fallen out of the rack: it stays so until the box is put back (<see cref="Rebox"/>).</summary>
    public void Spill(int orderIndex)
    {
        _orders[orderIndex].Status = OrderStatus.Spilled;
        Changed?.Invoke();
    }

    /// <summary>Marks an order boxed again (its fallen box was put back in the rack).</summary>
    public void Rebox(int orderIndex)
    {
        _orders[orderIndex].Status = OrderStatus.Boxed;
        Changed?.Invoke();
    }

    /// <summary>Marks an order delivered: its box left the rack for a customer (story 008).</summary>
    public void Deliver(int orderIndex)
    {
        _orders[orderIndex].Status = OrderStatus.Delivered;
        Changed?.Invoke();
    }

    /// <summary>Puts a boxed order back to "to do" (its box was thrown away).</summary>
    public void Unbox(int orderIndex)
    {
        _orders[orderIndex].Status = OrderStatus.ToDo;
        Changed?.Invoke();
    }
}
