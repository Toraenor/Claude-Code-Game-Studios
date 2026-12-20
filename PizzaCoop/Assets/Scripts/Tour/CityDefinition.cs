using UnityEngine;

/// <summary>
/// A city of the tour (story 019): a fixed id, a name, its pizza, its shifts in order and the stars the tour must hold
/// before it opens. The number of shifts is the length of <see cref="shifts"/>.
/// </summary>
[CreateAssetMenu(fileName = "City", menuName = "PizzaRush/Tour/City")]
public class CityDefinition : ScriptableObject
{
    [Tooltip("Fixed id. Never change it once shipped.")]
    public string id = "city";
    [Tooltip("Name shown on its card.")]
    public string displayName = "City";
    [Tooltip("The city's pizza, shown on its card.")]
    public string pizzaName = "Margherita";
    [Tooltip("Its shifts, in the order they open.")]
    public ShiftDefinition[] shifts = new ShiftDefinition[0];
    [Tooltip("Stars the whole tour must hold before this city opens. Starting value: one per shift of the cities before it.")]
    [Min(0)] public int starsToOpen;
}
