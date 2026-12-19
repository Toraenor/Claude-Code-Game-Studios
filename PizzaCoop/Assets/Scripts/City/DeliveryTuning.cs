using UnityEngine;

/// <summary>
/// Values of a shift in the city: how long it lasts, how long a customer waits, the points a delivery earns and a lost
/// order costs, the points each star needs, where customers may stand, the size of a stop's zone and how slowly the truck
/// must go to deliver. Implements stories 008 and 018 (design/game-brief.md, Goal and fail state). The numbers are
/// starting values to tune by playing; each level can have its own asset.
/// Units: metres, seconds, m/s, points.
/// </summary>
[CreateAssetMenu(fileName = "DeliveryTuning", menuName = "PizzaRush/Delivery Tuning")]
public class DeliveryTuning : ScriptableObject
{
    [Header("Shift")]
    [Tooltip("How long a shift lasts (s). Deliveries add no time.")]
    [Min(1f)] public float shiftSeconds = 300f;
    [Tooltip("Points needed for the first, second and third star. Three rising numbers.")]
    public int[] starPoints = { 300, 450, 600 };

    [Header("Customers")]
    [Tooltip("How long a customer waits for their pizza, from the moment the order appears (s). Then the order is lost.")]
    [Min(1f)] public float patienceSeconds = 120f;
    [Tooltip("A customer's beacon blinks when this little of their wait is left (s).")]
    public float blinkSeconds = 20f;
    [Tooltip("The colour of each waiting customer's beacon, arrow and board letter, in order (A, B, C...). Reused when there are more customers.")]
    public Color[] customerColors =
    {
        new Color(1f, 0.25f, 0.55f), new Color(0.12f, 0.71f, 0.66f), new Color(1f, 0.54f, 0.12f),
    };
    [Tooltip("The letter of each waiting customer, in order.")]
    public string customerLetters = "ABC";

    [Header("Points")]
    [Tooltip("Points for a pizza delivered the moment it was ordered.")]
    public int maxPoints = 100;
    [Tooltip("Points for a pizza delivered at the last second of the wait. Points fall in a straight line from the most to this.")]
    public int minPoints = 40;
    [Tooltip("Points are rounded to the nearest multiple of this.")]
    [Min(1)] public int pointStep = 5;
    [Tooltip("Points a lost order costs. The score never goes below 0.")]
    public int lostOrderPoints = 30;

    [Header("Destinations")]
    [Tooltip("Seed of the stop choice: the same seed and the same play give the same stops.")]
    public int seed = 11;
    [Tooltip("A new customer stands at least this far (straight line) from the truck, so a trip needs a route choice (m).")]
    public float minLegDistance = 160f;
    [Tooltip("A new customer stands at least this far from the other waiting customers (m).")]
    public float minCustomerGap = 80f;
    [Tooltip("A stop keeps this far from the district's ends along its street (m).")]
    public float endClearance = 25f;

    [Header("Delivering")]
    [Tooltip("Radius of a stop's zone on the ground (m). A street is 16 m wide, so 10 reaches both lanes.")]
    public float zoneRadius = 10f;
    [Tooltip("The truck delivers only while going slower than this (m/s).")]
    public float slowSpeed = 8f;

    /// <summary>The colour of waiting customer <paramref name="slot"/> (0 = A).</summary>
    public Color ColorOf(int slot) => customerColors.Length == 0 ? Color.white : customerColors[slot % customerColors.Length];

    /// <summary>The letter of waiting customer <paramref name="slot"/> (0 = A).</summary>
    public string LetterOf(int slot) => string.IsNullOrEmpty(customerLetters) ? (slot + 1).ToString() : customerLetters[slot % customerLetters.Length].ToString();
}
