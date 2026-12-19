using NUnit.Framework;

/// <summary>
/// Story 034 (production/epics/pizza-rush-3d/story-034-keep-the-truck-moving.md): which customer a thief goes for.
/// </summary>
public class RivalGangTests
{
    private const float Trip = 32f;   // the game's trip: 260 m at 8 m/s, about 32 s

    private static int Pick(params float[] waitLeft) => RivalGang.PickTarget(waitLeft.Length, i => waitLeft[i], Trip);

    [Test]
    public void PickTarget_GoesForTheOrderWithTheLeastTimeLeft()
    {
        Assert.AreEqual(1, Pick(90f, 60f, 110f));
    }

    [Test]
    public void PickTarget_AfterATheft_LeavesTheFreshOrderAlone()
    {
        // Slot 0 was just stolen: its new customer waits the full 120 s
        Assert.AreEqual(2, Pick(120f, 85f, 70f));
    }

    [Test]
    public void PickTarget_SkipsAnOrderThatRunsOutBeforeTheVanGetsThere()
    {
        Assert.AreEqual(0, Pick(50f, 20f, 100f));
    }

    [Test]
    public void PickTarget_WhenEveryOrderRunsOutFirst_GoesForTheMostWaitLeft()
    {
        Assert.AreEqual(1, Pick(10f, 30f, 5f));
    }

    [Test]
    public void PickTarget_WithNobodyWaiting_IsNone()
    {
        Assert.AreEqual(-1, Pick());
    }
}
