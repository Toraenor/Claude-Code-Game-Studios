using UnityEngine;

/// <summary>
/// Every tuning value of the cutting board (story 020): how many presses slice an ingredient, and what a hard turn does
/// to what lies on it. Units: metres, seconds.
/// </summary>
[CreateAssetMenu(fileName = "CuttingBoardTuning", menuName = "PizzaRush/Cutting Board Tuning")]
public class CuttingBoardTuning : ScriptableObject
{
    [Header("Slicing")]
    [Tooltip("Presses of Act that slice what lies on the board. Story 020: 3, to tune by playing.")]
    [Min(1)] public int presses = 3;

    [Header("The truck's push")]
    [Tooltip("A turn or brake pushing harder than this (m/s^2, the kitchen's felt push) slides the item on the board and interrupts the slicing. The same value as the counter's grip (Kitchen Physics Tuning).")]
    [Min(0f)] public float slidePush = 6f;
    [Tooltip("How far the item slides (m) for each m/s of push in a step.")]
    [Min(0f)] public float slideScale = 0.08f;
    [Tooltip("How far from the board's edge the item stays (m).")]
    [Min(0f)] public float edgeInset = 0.08f;
    [Tooltip("Seconds after a slide before the cook can slice again. The presses made so far are kept.")]
    [Min(0f)] public float steadySeconds = 0.6f;
}
