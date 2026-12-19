using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// What the end screen shows about a run, and the scoring rules of a shift (story 018): the points a delivery earns, what a
/// lost order costs, and the stars the points give. Plain data, no engine types, so the rules are unit-testable.
/// </summary>
public struct RunStats
{
    /// <summary>How the run ended.</summary>
    public RunOutcome Outcome;
    /// <summary>Points scored in a shift.</summary>
    public int Score;
    /// <summary>Points needed for each star, rising; null when the run is not a delivery shift.</summary>
    public IReadOnlyList<int> StarPoints;
    /// <summary>Deliveries made, and orders lost because their customer gave up.</summary>
    public int Delivered, Lost;
    /// <summary>Pizzas boxed during a shift (in the rack at the end of any other run), and pizzas ordered.</summary>
    public int Boxed, Ordered;
    /// <summary>Crashes the truck had during the run.</summary>
    public int Crashes;
    /// <summary>Times the cook dropped what they were holding.</summary>
    public int Dropped;
    /// <summary>Highest speed reached, in km/h.</summary>
    public float TopSpeedKmh;

    /// <summary>One star for each number in <paramref name="starPoints"/> that the score reaches. Nothing else counts.</summary>
    public static int StarsFor(int score, IReadOnlyList<int> starPoints) => starPoints.Count(needed => score >= needed);

    /// <summary>Points the next star needs, or null when every star is earned.</summary>
    public static int? NextStarAt(int score, IReadOnlyList<int> starPoints)
    {
        foreach (int needed in starPoints)
            if (score < needed) return needed;
        return null;
    }

    /// <summary>
    /// Points for a delivery: <c>(min + (max - min) * waitLeft / patience) * (1 - coldLoss * cold)</c>, rounded to the
    /// nearest <paramref name="step"/>. The wait left is clamped to 0..patience; <paramref name="cold"/> is how cold the box
    /// was (0 hot, 1 cold, story 034) and <paramref name="coldLoss"/> the share of the points a cold pizza loses.
    /// </summary>
    public static int DeliveryPoints(float waitLeft, float patience, int min, int max, int step, float cold = 0f, float coldLoss = 0f)
    {
        float share = patience > 0f ? Math.Max(0f, Math.Min(1f, waitLeft / patience)) : 0f;
        float points = (min + (max - min) * share) * (1f - Clamp01(coldLoss) * Clamp01(cold));
        int s = Math.Max(1, step);
        return (int)Math.Round(points / s, MidpointRounding.AwayFromZero) * s;
    }

    /// <summary>
    /// How cold a box is (story 034): 0 while it is younger than <paramref name="hotSeconds"/>, then rising in a straight
    /// line to 1 over <paramref name="coolingSeconds"/>.
    /// </summary>
    public static float ColdShare(float age, float hotSeconds, float coolingSeconds) =>
        coolingSeconds > 0f ? Clamp01((age - hotSeconds) / coolingSeconds) : age > hotSeconds ? 1f : 0f;

    private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));

    /// <summary>The score after an order is lost: <paramref name="penalty"/> fewer points, never below 0.</summary>
    public static int AfterLostOrder(int score, int penalty) => Math.Max(0, score - penalty);
}
