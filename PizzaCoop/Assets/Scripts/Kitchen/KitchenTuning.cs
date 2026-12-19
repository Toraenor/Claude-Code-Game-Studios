using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every tuning value of the kitchen and the cook. Implements story-003 (design/game-brief.md,
/// MVP feature 5). Defaults are the values of prototypes/pizza-rush-2/config.js and index.html.
/// Units: metres, seconds.
/// </summary>
[CreateAssetMenu(fileName = "KitchenTuning", menuName = "PizzaRush/Kitchen Tuning")]
public class KitchenTuning : ScriptableObject
{
    [Header("Oven")]
    [Tooltip("Seconds in the oven until the pizza is ready.")]
    [Min(0.1f)] public float bakeTime = 6f;
    [Tooltip("Seconds in the oven until the pizza burns.")]
    [Min(0.1f)] public float burnTime = 13f;
    [Tooltip("A pizza that has been in the oven longer than this (s) can take no more toppings.")]
    public float toppingCookLimit = 0.3f;

    [Header("Orders")]
    [Tooltip("Orders open at any time, one per row of the board and, in the city, one per waiting customer. A delivered or lost order is replaced at once. Keep it at or under the rack's slots.")]
    [Min(1)] public int openOrders = 3;
    [Tooltip("At most this many open orders are the same recipe. Ignored when the menu is too short for it.")]
    [Min(1)] public int maxSameRecipe = 2;
    [Tooltip("Seed of the order draw: the same seed gives the same orders.")]
    public int orderSeed = 1;
    [Tooltip("The recipes orders are drawn from.")]
    public List<Recipe> recipes = new List<Recipe>
    {
        new Recipe { name = "Margherita", toppings = new[] { Ingredient.Sauce, Ingredient.Cheese } },
        new Recipe { name = "Pepperoni", toppings = new[] { Ingredient.Sauce, Ingredient.Cheese, Ingredient.Pepperoni } },
        new Recipe { name = "Funghi", toppings = new[] { Ingredient.Sauce, Ingredient.Cheese, Ingredient.Mushrooms } },
        new Recipe { name = "Bianca", toppings = new[] { Ingredient.Cheese, Ingredient.Mushrooms } },
    };

    [Header("Cook")]
    [Tooltip("Walking speed (m/s).")]
    public float walkSpeed = 2.6f;
    [Tooltip("How fast the cook reaches walking speed (m/s^2).")]
    public float walkAccel = 20f;
    [Tooltip("Radius of the cook's body for walls and stations (m).")]
    public float cookRadius = 0.26f;
    [Tooltip("The cook can use a station when the gap between the cook's centre and the station's footprint is under this (m).")]
    public float reach = 0.5f;
    [Tooltip("The cook can pick up or add to a pizza on the counter when it is within this distance of the cook's centre (m).")]
    public float counterPizzaReach = 0.8f;
    [Tooltip("Radius of a pizza, for keeping it on the counter (m).")]
    public float pizzaRadius = 0.24f;

    [Header("Messages")]
    [Tooltip("Seconds a message ('Raw! Bake it first') stays on screen.")]
    public float messageSeconds = 1.4f;
}
