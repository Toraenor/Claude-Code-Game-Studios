using UnityEngine;

/// <summary>
/// One ingredient of the kitchen: what a bin holds and what can go on a pizza. A new ingredient is a new asset in
/// Assets/Data/Ingredients/, with no code. A prepared ingredient (sliced mushrooms) is an ingredient of its own.
/// Items, recipes and bins hold a reference to the asset; the id is what stays fixed if the asset is renamed or moved.
/// Implements story-020 (design/game-brief.md; plan in design/expansion/expansion-directions.md).
/// </summary>
[CreateAssetMenu(fileName = "Ingredient", menuName = "PizzaRush/Ingredient")]
public class IngredientDefinition : ScriptableObject
{
    [Tooltip("Fixed id, lower case, unique among ingredients. Never change it once the ingredient is in the game.")]
    public string id;
    [Tooltip("Name shown to the player: in prompts ('Take Cheese') and, in lower case, on the order board.")]
    public string displayName;
    [Tooltip("Tints the loose look.")]
    public Color color = Color.white;
    [Tooltip("How it looks carried or lying about: a plain prefab (no scripts of the game), tinted with the colour.")]
    public GameObject looseLook;
    [Tooltip("Its icon on the order tickets (story 020): a flat drawing whose shape tells it apart, never its colour alone. A prepared ingredient has its own. Empty: its name is shown instead.")]
    public Sprite icon;
    [Tooltip("How it looks on a pizza: a plain prefab placed at the pizza's centre. Empty for the base.")]
    public GameObject pizzaLook;
    [Header("Prepared ingredients")]
    [Tooltip("The ingredient a machine makes this from (mushrooms for sliced mushrooms); empty for one taken from a bin.")]
    public IngredientDefinition madeFrom;

    [Space]
    [Tooltip("Rolled out on the counter into a pizza base instead of going on a pizza (dough). Never a topping.")]
    public bool isBase;
}
