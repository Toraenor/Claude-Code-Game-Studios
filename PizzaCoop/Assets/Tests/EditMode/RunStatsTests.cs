using NUnit.Framework;

/// <summary>The end-screen star rule (design/ux/alpha-player-flow.md, AC17).</summary>
public class RunStatsTests
{
    [TestCase(RunOutcome.LostTimeUp, 0, 0f, 0)]
    [TestCase(RunOutcome.LostOrdersMissing, 0, 90f, 0)]
    [TestCase(RunOutcome.Won, 9, 5f, 1)]
    [TestCase(RunOutcome.Won, 3, 5f, 2)]
    [TestCase(RunOutcome.Won, 9, 20f, 2)]
    [TestCase(RunOutcome.Won, 0, 34f, 3)]
    [TestCase(RunOutcome.Won, RunStats.SmoothCrashes, RunStats.GoodTimeLeft, 3)]
    public void Stars_FollowTheRule(RunOutcome outcome, int crashes, float timeLeft, int expected)
    {
        var stats = new RunStats { Outcome = outcome, Crashes = crashes, TimeLeft = timeLeft };
        Assert.AreEqual(expected, stats.Stars());
    }

    [Test]
    public void Stars_NeverExceedTheMaximum()
    {
        var stats = new RunStats { Outcome = RunOutcome.Won, Crashes = 0, TimeLeft = 999f };
        Assert.LessOrEqual(stats.Stars(), RunStats.MaxStars);
    }
}
