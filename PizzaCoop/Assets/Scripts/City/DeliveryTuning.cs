using UnityEngine;

/// <summary>
/// Values of the delivery run in the city: how many deliveries, how the timer is built, the size of a
/// destination's zone and how slowly the truck must go to deliver. Implements story-008 (design/game-brief.md,
/// MVP feature 4 revised after play, and Goal and fail state). The numbers are starting values to tune by playing.
/// Units: metres, seconds, m/s.
/// </summary>
[CreateAssetMenu(fileName = "DeliveryTuning", menuName = "PizzaRush/Delivery Tuning")]
public class DeliveryTuning : ScriptableObject
{
    [Header("Deliveries")]
    [Tooltip("Destinations in a run, one active at a time. One per order, so it should not exceed the kitchen's order count.")]
    [Min(1)] public int deliveries = 6;
    [Tooltip("Seed of the destination choice: the same seed gives the same run.")]
    public int seed = 11;
    [Tooltip("A destination is at least this far (straight line) from the one before it, so a trip needs a route choice (m).")]
    public float minLegDistance = 160f;
    [Tooltip("A destination keeps this far from the district's ends along its street (m).")]
    public float endClearance = 25f;

    [Header("Delivering")]
    [Tooltip("Radius of a destination's zone on the ground (m). A street is 16 m wide, so 10 reaches both lanes.")]
    public float zoneRadius = 10f;
    [Tooltip("The truck delivers only while going slower than this (m/s).")]
    public float slowSpeed = 8f;

    [Header("Timer")]
    [Tooltip("Demanding average speed the allowance for a trip is computed at (m/s).")]
    public float averageSpeed = 14f;
    [Tooltip("The straight-line distance is multiplied by this to stand for the way round the blocks.")]
    public float pathFactor = 1.3f;
    [Tooltip("Seconds added to every trip (and to the first) on top of distance / average speed.")]
    public float marginSeconds = 8f;
}
