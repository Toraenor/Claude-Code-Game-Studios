/// <summary>What the end screen shows about a run (plain data, no engine types, so the star rule is unit-testable).</summary>
public struct RunStats
{
    /// <summary>How the run ended.</summary>
    public RunOutcome Outcome;
    /// <summary>Deliveries made and deliveries in the run (0 total = not a delivery run).</summary>
    public int Delivered, Total;
    /// <summary>Pizzas in the rack at the end, and pizzas ordered.</summary>
    public int Boxed, Ordered;
    /// <summary>Crashes the truck had during the run.</summary>
    public int Crashes;
    /// <summary>Times the cook dropped what they were holding.</summary>
    public int Dropped;
    /// <summary>Seconds left on the timer (0 when time ran out).</summary>
    public float TimeLeft;
    /// <summary>Highest speed reached, in km/h.</summary>
    public float TopSpeedKmh;

    /// <summary>Crashes allowed for the "smooth driver" star.</summary>
    public const int SmoothCrashes = 3;
    /// <summary>Seconds left needed for the "in good time" star.</summary>
    public const float GoodTimeLeft = 20f;
    /// <summary>The most stars a run can earn.</summary>
    public const int MaxStars = 3;

    /// <summary>
    /// 0 stars when the run was lost; otherwise 1 for winning, +1 for at most <see cref="SmoothCrashes"/> crashes,
    /// +1 for at least <see cref="GoodTimeLeft"/> seconds left.
    /// </summary>
    public int Stars()
    {
        if (Outcome != RunOutcome.Won) return 0;
        int stars = 1;
        if (Crashes <= SmoothCrashes) stars++;
        if (TimeLeft >= GoodTimeLeft) stars++;
        return stars;
    }
}
