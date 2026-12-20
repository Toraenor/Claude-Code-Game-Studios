using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

/// <summary>The orders of a shift (story 018): one per waiting customer, refilled when delivered or lost, boxes counted by pizza.</summary>
public class OrderListTests
{
    private const int OpenOrders = 3, MaxSame = 2, Seed = 1, Many = 200;
    private const float Bake = 6f, Burn = 13f;

    // Stand-ins for the ingredient assets (story 020): recipes compare them by reference
    private static readonly IngredientDefinition Sauce = Ingredient("sauce"), Cheese = Ingredient("cheese"),
        Pepperoni = Ingredient("pepperoni"), Mushrooms = Ingredient("mushrooms");

    private static IngredientDefinition Ingredient(string id)
    {
        IngredientDefinition ingredient = UnityEngine.ScriptableObject.CreateInstance<IngredientDefinition>();
        ingredient.id = ingredient.displayName = id;
        return ingredient;
    }

    private static List<Recipe> Menu(int recipes)
    {
        IngredientDefinition[][] toppings =
        {
            new[] { Sauce, Cheese }, new[] { Sauce, Cheese, Pepperoni },
            new[] { Sauce, Cheese, Mushrooms }, new[] { Cheese, Mushrooms },
        };
        return toppings.Take(recipes).Select((t, i) => new Recipe { name = "Recipe " + i, toppings = t }).ToList();
    }

    private static OrderList Make(int recipes, int seed = Seed) => new OrderList(Menu(recipes), OpenOrders, MaxSame, seed);

    private static KitchenItem Baked(Recipe recipe)
    {
        KitchenItem pizza = KitchenItem.NewBase();
        foreach (IngredientDefinition topping in recipe.toppings) pizza.AddTopping(topping);
        pizza.CookSeconds = Bake;
        return pizza;
    }

    private static int Box(OrderList orders, Recipe recipe)
    {
        Assert.AreEqual(BoxResult.Boxed, orders.TryBox(Baked(recipe), Bake, Burn, out int index));
        return index;
    }

    private static Recipe RecipeAt(OrderList orders, int row) => orders.Orders[orders.Open[row]].Recipe;

    private static IReadOnlyList<IngredientDefinition>[] Boxes(params Recipe[] recipes) => recipes.Select(r => (IReadOnlyList<IngredientDefinition>)r.toppings).ToArray();

    private static readonly IReadOnlyList<IngredientDefinition>[] None = new IReadOnlyList<IngredientDefinition>[0];

    // Closes the open order of a row that changes every time: delivered, or lost every third time. As the kitchen does,
    // the list is told afterwards that no box is left (the delivered one left the rack)
    private static void CloseOne(OrderList orders, int n)
    {
        int order = orders.Open[n % OpenOrders];
        if (n % 3 == 2) orders.Lose(order);
        else
        {
            Box(orders, orders.Orders[order].Recipe);
            orders.Deliver(order);
        }
        orders.SyncBoxes(None, None);
    }

    private static string[] Names(OrderList orders) => orders.Orders.Select(o => o.Recipe.name).ToArray();

    [TestCase(4)]
    [TestCase(3)]
    [TestCase(2)]
    [TestCase(1)]
    public void ThreeOrdersAreAlwaysOpen(int recipes)
    {
        OrderList orders = Make(recipes);
        for (int n = 0; n < Many; n++)
        {
            Assert.AreEqual(OpenOrders, orders.Open.Count);
            Assert.IsTrue(orders.Open.All(i => orders.Orders[i].Status != OrderStatus.Delivered && orders.Orders[i].Status != OrderStatus.Lost));
            Assert.AreEqual(OpenOrders + n, orders.Orders.Count);
            CloseOne(orders, n);
        }
    }

    [TestCase(4)]
    [TestCase(3)]
    [TestCase(2)]
    public void AtMostTwoOpenOrdersShareARecipe(int recipes)
    {
        for (int seed = 0; seed < 20; seed++)
        {
            OrderList orders = Make(recipes, seed);
            for (int n = 0; n < Many; n++)
            {
                Assert.LessOrEqual(orders.Open.GroupBy(i => orders.Orders[i].Recipe).Max(g => g.Count()), MaxSame);
                CloseOne(orders, n);
            }
        }
    }

    [Test]
    public void EveryRecipeKeepsComingUp()
    {
        OrderList orders = Make(4);
        for (int n = 0; n < Many; n++) CloseOne(orders, n);
        foreach (var recipe in orders.Orders.GroupBy(o => o.Recipe.name)) Assert.Greater(recipe.Count(), Many / 10, recipe.Key);
    }

    [Test]
    public void TheSameSeedAndPlay_GiveTheSameOrders()
    {
        OrderList a = Make(4), b = Make(4), other = Make(4, Seed + 1);
        for (int n = 0; n < Many; n++) { CloseOne(a, n); CloseOne(b, n); CloseOne(other, n); }
        CollectionAssert.AreEqual(Names(a), Names(b));
        CollectionAssert.AreNotEqual(Names(a), Names(other));
    }

    [Test]
    public void TheNewOrderTakesTheRowOfTheDeliveredOrLostOne()
    {
        OrderList orders = Make(4);
        int[] before = orders.Open.ToArray();
        orders.Deliver(before[2]);
        CollectionAssert.AreEqual(new[] { before[0], before[1], OpenOrders }, orders.Open);
        orders.Lose(before[0]);
        CollectionAssert.AreEqual(new[] { OpenOrders + 1, before[1], OpenOrders }, orders.Open);
        Assert.AreEqual(OrderStatus.Delivered, orders.Orders[before[2]].Status);
        Assert.AreEqual(OrderStatus.Lost, orders.Orders[before[0]].Status);
        Assert.Throws<ArgumentException>(() => orders.Lose(before[0]), "a closed order cannot be closed again");
    }

    [Test]
    public void SyncBoxes_KeptBoxesAreBoxed_FloorBoxesAreOnTheFloor_FirstRowFirst()
    {
        OrderList orders = Make(1);   // a single recipe: every open order is the same pizza
        Recipe pizza = RecipeAt(orders, 0);
        orders.SyncBoxes(Boxes(pizza), Boxes(pizza));
        CollectionAssert.AreEqual(new[] { OrderStatus.Boxed, OrderStatus.Spilled, OrderStatus.ToDo }, orders.Open.Select(i => orders.Orders[i].Status));
        orders.SyncBoxes(None, None);
        Assert.IsTrue(orders.Open.All(i => orders.Orders[i].Status == OrderStatus.ToDo), "boxes thrown away: to do again");
    }

    [Test]
    public void SyncBoxes_ABoxOfAnotherPizza_CoversNothing()
    {
        OrderList orders = Make(4);
        Recipe notOrdered = Menu(4).First(r => orders.Open.All(i => orders.Orders[i].Recipe.name != r.name));
        orders.SyncBoxes(Boxes(notOrdered), None);
        Assert.IsTrue(orders.Open.All(i => orders.Orders[i].Status == OrderStatus.ToDo));
        Assert.AreEqual(0, orders.CoveredBy(Boxes(notOrdered)));
    }

    [Test]
    public void ABoxMadeForALostOrder_CoversTheNextOrderOfTheSamePizza()
    {
        OrderList orders = Make(1);
        Recipe pizza = RecipeAt(orders, 0);
        int first = Box(orders, pizza);
        orders.Lose(first);
        Assert.AreEqual(OrderStatus.ToDo, orders.Orders[orders.Open[0]].Status, "the new order starts to do");
        orders.SyncBoxes(Boxes(pizza), None);   // the box is still in the rack
        Assert.AreEqual(OrderStatus.Boxed, orders.Orders[orders.Open[0]].Status);
        Assert.AreEqual(OrderStatus.Lost, orders.Orders[first].Status, "a closed order keeps its state");
    }

    [Test]
    public void TryBox_RefusesAPizzaEveryOpenOrderOfWhichIsBoxed()
    {
        OrderList orders = Make(1);
        Recipe pizza = RecipeAt(orders, 0);
        for (int i = 0; i < OpenOrders; i++) Box(orders, pizza);
        Assert.AreEqual(BoxResult.NobodyOrdered, orders.TryBox(Baked(pizza), Bake, Burn, out _));
        Assert.AreEqual(OpenOrders, orders.BoxedCount);
        Assert.IsTrue(orders.AllBoxed);
        Assert.AreEqual(OpenOrders, orders.CoveredBy(Boxes(pizza, pizza, pizza, pizza)), "a box covers one order at most");
    }

    [Test]
    public void BoxedCount_CountsPizzasBoxed_EvenWhenTheBoxIsThrownAway()
    {
        OrderList orders = Make(4);
        Box(orders, RecipeAt(orders, 0));
        orders.SyncBoxes(None, None);
        Assert.AreEqual(1, orders.BoxedCount);
        Assert.AreEqual(OrderStatus.ToDo, orders.Orders[orders.Open[0]].Status);
    }
}
