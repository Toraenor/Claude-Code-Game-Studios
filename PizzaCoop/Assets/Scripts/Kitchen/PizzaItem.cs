using System.Collections.Generic;

/// <summary>How far a pizza has cooked.</summary>
public enum PizzaStage { Raw, Baked, Burnt }

/// <summary>What a carried or placed thing is.</summary>
public enum ItemKind { Ingredient, Pizza, Box }

/// <summary>
/// Anything the cook can carry or put down: a raw ingredient from a bin, a pizza (a base with
/// toppings and a cook time), or a boxed pizza. Plain C#, no engine types.
/// Implements story-003 (design/game-brief.md, MVP feature 5).
/// </summary>
public class KitchenItem
{
    private readonly List<IngredientDefinition> _toppings = new List<IngredientDefinition>();

    /// <summary>Ingredient, pizza or box.</summary>
    public ItemKind Kind { get; }
    /// <summary>Which ingredient this is (kind Ingredient only; null otherwise).</summary>
    public IngredientDefinition Ingredient { get; }
    /// <summary>Index of the order a box fills (kind Box only).</summary>
    public int Order { get; }
    /// <summary>Toppings on the pizza, or on the pizza inside the box.</summary>
    public IReadOnlyList<IngredientDefinition> Toppings => _toppings;
    /// <summary>Seconds spent in the oven.</summary>
    public float CookSeconds { get; set; }
    /// <summary>When the pizza was boxed (game time in seconds, kind Box only), so the box can cool (story 034).</summary>
    public float BoxedAt { get; set; }

    private KitchenItem(ItemKind kind, IngredientDefinition ingredient, int order)
    {
        Kind = kind;
        Ingredient = ingredient;
        Order = order;
    }

    /// <summary>A fresh ingredient, as taken from its bin.</summary>
    public static KitchenItem FromBin(IngredientDefinition ingredient) => new KitchenItem(ItemKind.Ingredient, ingredient, -1);

    /// <summary>A rolled-out raw base with no toppings.</summary>
    public static KitchenItem NewBase() => new KitchenItem(ItemKind.Pizza, null, -1);

    /// <summary>A box filling the given order, holding a pizza with these toppings.</summary>
    public static KitchenItem NewBox(int order, IEnumerable<IngredientDefinition> toppings)
    {
        KitchenItem box = new KitchenItem(ItemKind.Box, null, order);
        box._toppings.AddRange(toppings);
        return box;
    }

    /// <summary>True when the pizza already has this topping.</summary>
    public bool HasTopping(IngredientDefinition ingredient) => _toppings.Contains(ingredient);

    /// <summary>Adds a topping to the pizza.</summary>
    public void AddTopping(IngredientDefinition ingredient) => _toppings.Add(ingredient);

    /// <summary>Raw below the bake time, burnt from the burn time on, baked in between.</summary>
    public PizzaStage StageFor(float bakeTime, float burnTime) =>
        CookSeconds >= burnTime ? PizzaStage.Burnt : CookSeconds >= bakeTime ? PizzaStage.Baked : PizzaStage.Raw;
}

/// <summary>
/// The oven's one slot and its timing: a pizza inside cooks with time, is ready at the bake time and
/// burns at the burn time. Plain C#; the oven station drives it with the frame time.
/// </summary>
public class OvenSlot
{
    private readonly float _bakeTime;
    private readonly float _burnTime;

    /// <summary>The pizza inside, or null.</summary>
    public KitchenItem Pizza { get; private set; }

    /// <summary>True when nothing is in the oven.</summary>
    public bool IsEmpty => Pizza == null;

    /// <summary>Stage of the pizza inside (Raw when empty).</summary>
    public PizzaStage Stage => Pizza == null ? PizzaStage.Raw : Pizza.StageFor(_bakeTime, _burnTime);

    /// <summary>Cook time of the pizza inside as a fraction of the burn time (0 when empty).</summary>
    public float Progress => Pizza == null ? 0f : System.Math.Min(1f, Pizza.CookSeconds / _burnTime);

    /// <summary>Creates a slot with the given bake and burn times in seconds.</summary>
    public OvenSlot(float bakeTime, float burnTime)
    {
        _bakeTime = bakeTime;
        _burnTime = burnTime;
    }

    /// <summary>Puts a pizza in (keeps the cook time it already has).</summary>
    public void Put(KitchenItem pizza) => Pizza = pizza;

    /// <summary>Takes the pizza out and returns it.</summary>
    public KitchenItem Take()
    {
        KitchenItem pizza = Pizza;
        Pizza = null;
        return pizza;
    }

    /// <summary>Cooks the pizza inside for this many seconds. Returns the stage afterwards.</summary>
    public PizzaStage Tick(float seconds)
    {
        if (Pizza != null) Pizza.CookSeconds += seconds;
        return Stage;
    }
}
