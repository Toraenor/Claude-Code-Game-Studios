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

    [Header("Hot pizzas (story 034)")]
    [Tooltip("A box stays hot this long after boxing (s).")]
    public float hotSeconds = 20f;
    [Tooltip("Then it cools to cold over this long (s).")]
    public float coolingSeconds = 40f;
    [Tooltip("Share of a delivery's points a fully cold pizza loses (0 = cooling costs nothing).")]
    [Range(0f, 1f)] public float coldLoss = 0.5f;
    [Tooltip("A box more than this cold (0 hot, 1 cold) shows COLD! on the board and on its delivery's points.")]
    [Range(0f, 1f)] public float coldShownAbove = 0.5f;

    [Header("Rival gang (story 034)")]
    [Tooltip("Rival vans steal orders and ram a parked truck. Off: nothing of the gang appears.")]
    public bool rivalsOn = true;
    [Tooltip("The first thief sets off this long into the shift (s).")]
    public float firstRivalSeconds = 10f;
    [Tooltip("Then a thief sets off every this many seconds, at least...")]
    public float rivalIntervalMin = 25f;
    [Tooltip("...and at most (picked between the two, seeded).")]
    public float rivalIntervalMax = 35f;
    [Tooltip("A thief starts this far from its customer, measured along the streets (m).")]
    public float rivalStartDistance = 260f;
    [Tooltip("The start may be this share nearer or farther, so the thief can start at one of several crossings.")]
    [Range(0f, 1f)] public float rivalStartSlack = 0.25f;
    [Tooltip("How fast a thief drives (m/s).")]
    public float rivalSpeed = 8f;
    [Tooltip("The truck counts as parked below this speed (m/s), outside every customer's zone.")]
    public float parkedSpeed = 1.5f;
    [Tooltip("A truck parked this long draws a rammer (s).")]
    public float parkedSeconds = 6f;
    [Tooltip("A rammer starts this far from the truck, measured along the streets (m).")]
    public float rammerStartDistance = 70f;
    [Tooltip("How fast a rammer drives (m/s).")]
    public float rammerSpeed = 15f;
    [Tooltip("A rammer gives up once the truck is this far from where it parked (m).")]
    public float rammerGiveUpDistance = 20f;
    [Tooltip("A van never appears closer than this to the truck (m).")]
    public float rivalSpawnClear = 60f;
    [Tooltip("A van drives on this far past its customer or the truck before it goes (m).")]
    public float rivalDriveOnMetres = 30f;
    [Tooltip("A van that gave up or did its job goes once this far from the truck (m)...")]
    public float rivalVanishDistance = 90f;
    [Tooltip("...or at the latest this long after (s).")]
    public float rivalLeaveSeconds = 20f;
    [Tooltip("The gang's paint, on the vans and their HUD arrows.")]
    public Color rivalColor = new Color(0.36f, 0.16f, 0.5f);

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
