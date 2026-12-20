using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One shift of a city (story 019): a fixed id for the save file, a name, and the values it plays with. Its length, its
/// star numbers and its customer seed are the <see cref="DeliveryTuning"/> it uses (<c>shiftSeconds</c>, <c>starPoints</c>,
/// <c>seed</c>), its order seed is its <see cref="KitchenTuning"/>'s <c>orderSeed</c>, and its map, hazards and traffic are
/// its <see cref="CityTuning"/> (same city seed, same map). A new shift is a new asset: no code, no scene.
/// <see cref="ShiftLoader"/> hands these values to the game scene's systems.
/// </summary>
[CreateAssetMenu(fileName = "Shift", menuName = "PizzaRush/Tour/Shift")]
public class ShiftDefinition : ScriptableObject
{
    [Tooltip("Fixed id kept in the save file. Never change it once players have stars on it.")]
    public string id = "city-1";
    [Tooltip("Name shown on the city select and the end screen.")]
    public string displayName = "Shift";
    [Tooltip("City values: the map (its seed), the hazards and the traffic.")]
    public CityTuning city;
    [Tooltip("Delivery values: the shift length, the star numbers, the customer seed, points, cooling and the rival gang.")]
    public DeliveryTuning delivery;
    [Tooltip("Kitchen values: recipes, the order seed, the oven.")]
    public KitchenTuning kitchen;

    /// <summary>How long the shift lasts (s).</summary>
    public float ShiftSeconds => delivery != null ? delivery.shiftSeconds : 0f;

    /// <summary>Points each star needs, rising.</summary>
    public IReadOnlyList<int> StarPoints => delivery != null ? delivery.starPoints : System.Array.Empty<int>();

    /// <summary>How many stars the shift can give.</summary>
    public int StarCount => StarPoints.Count;
}
