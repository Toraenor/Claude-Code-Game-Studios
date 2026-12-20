// PROTOTYPE - NOT FOR PRODUCTION
// Question: is it fun when the cook needs the driver to hit a speed bump at the right moment?
using UnityEngine;

/// <summary>Every value of the grill prototype, editable while playing.</summary>
public class BurgerGrillTuning : ScriptableObject
{
    [Header("Kitchen")]
    [Tooltip("To the kitchen a pile of patties is this ingredient: it goes on a pizza and counts for the recipes (story 020).")]
    public IngredientDefinition patty;

    [Header("Cooking (seconds on the hot side)")]
    [Tooltip("A side is cooked after this long.")]
    public float cookSeconds = 6f;
    [Tooltip("A side is burnt after this long.")]
    public float burnSeconds = 15f;
    [Tooltip("Once both sides are cooked the patty burns at this share of the normal speed.")]
    [Range(0f, 1f)] public float doneBurnRate = 0.35f;

    [Header("Carrying")]
    [Tooltip("The most patties the cook can carry at once.")]
    public int stackSize = 4;
    [Tooltip("How far in from the counter's edge a pile is put down (m). More: it survives harder turns, but past 0.25 it gets hard to reach.")]
    public float restInset = 0.24f;

    [Header("Bump strength (upward jolt of the truck floor, m/s)")]
    [Tooltip("From here a bump is noticed: below Flip it only says TOO SLOW.")]
    public float noticeJolt = 0.6f;
    [Tooltip("From here a bump flips every patty.")]
    public float flipJolt = 1.6f;
    [Tooltip("From here patties fly off the grill.")]
    public float flingJolt = 3.4f;
    [Tooltip("From here half of them fly off, the most a hit ever costs (Kitchen Physics Tuning, Knock Share Max).")]
    public float flingAllJolt = 5f;
    [Tooltip("One bump counts once: the rear wheels must not flip the patties back (s).")]
    public float bumpCooldown = 1.2f;

    [Header("Flips")]
    [Tooltip("Time in the air (s).")]
    public float flipSeconds = 0.55f;
    public float flipHeight = 0.55f;
    [Tooltip("Flipping one patty by hand takes this long, and the cook cannot move meanwhile (s).")]
    public float handFlipSeconds = 1.3f;
    public int seed = 3;

    [Header("Colours")]
    public Color raw = new Color(0.86f, 0.42f, 0.42f);
    public Color cooked = new Color(0.45f, 0.24f, 0.12f);
    public Color burnt = new Color(0.09f, 0.07f, 0.07f);
}
