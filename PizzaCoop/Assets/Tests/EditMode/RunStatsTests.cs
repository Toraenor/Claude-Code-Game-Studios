using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>The scoring rules of a shift (story 018): points fall with the customer's wait, a lost order costs points, stars come from points only.</summary>
public class RunStatsTests
{
    private static readonly int[] Needed = { 300, 450, 600 };
    private const float Patience = 120f;
    private const int Min = 40, Max = 100, Step = 5;

    [TestCase(0, 0, 300)]
    [TestCase(299, 0, 300)]
    [TestCase(300, 1, 450)]
    [TestCase(449, 1, 450)]
    [TestCase(450, 2, 600)]
    [TestCase(599, 2, 600)]
    [TestCase(600, 3, null)]
    [TestCase(2000, 3, null)]
    public void StarsFor_CountsTheTargetsReached(int score, int stars, int? next)
    {
        Assert.AreEqual(stars, RunStats.StarsFor(score, Needed));
        Assert.AreEqual(next, RunStats.NextStarAt(score, Needed));
    }

    [TestCase(120f, 100)]   // delivered at once
    [TestCase(60f, 70)]     // half the wait
    [TestCase(0f, 40)]      // the last second
    [TestCase(119.9f, 100)]
    [TestCase(1f, 40)]      // 40.5 rounds to 40
    [TestCase(37.5f, 60)]   // 58.75 rounds to 60
    [TestCase(45f, 65)]     // 62.5: a half step rounds up
    public void DeliveryPoints_FallWithTheWait_RoundedToTheStep(float waitLeft, int points)
    {
        Assert.AreEqual(points, RunStats.DeliveryPoints(waitLeft, Patience, Min, Max, Step));
    }

    [TestCase(200f, 100)]
    [TestCase(-5f, 40)]
    public void DeliveryPoints_StayBetweenTheLeastAndTheMost(float waitLeft, int points)
    {
        Assert.AreEqual(points, RunStats.DeliveryPoints(waitLeft, Patience, Min, Max, Step));
    }

    [TestCase(100, 30, 70)]
    [TestCase(30, 30, 0)]
    [TestCase(20, 30, 0)]
    [TestCase(0, 30, 0)]
    public void ALostOrder_CostsPoints_NeverBelowZero(int score, int penalty, int after)
    {
        Assert.AreEqual(after, RunStats.AfterLostOrder(score, penalty));
    }

    [Test]
    public void TheGamesTuning_HasThreeRisingTargets_AndAColourAndLetterPerCustomer()
    {
        DeliveryTuning tuning = AssetDatabase.LoadAssetAtPath<DeliveryTuning>("Assets/Data/DeliveryTuning.asset");
        KitchenTuning kitchen = AssetDatabase.LoadAssetAtPath<KitchenTuning>("Assets/Data/KitchenTuning.asset");
        Assert.AreEqual(3, tuning.starPoints.Length);
        CollectionAssert.AreEqual(tuning.starPoints.OrderBy(n => n).Distinct(), tuning.starPoints);
        Assert.Greater(tuning.starPoints[0], 0);
        Assert.Greater(tuning.shiftSeconds, 0f);
        Assert.Greater(tuning.patienceSeconds, 0f);
        Assert.LessOrEqual(tuning.minPoints, tuning.maxPoints);
        Assert.AreEqual(3, kitchen.openOrders, "three customers wait at once");
        Assert.GreaterOrEqual(tuning.customerColors.Length, kitchen.openOrders, "a colour per waiting customer");
        Assert.GreaterOrEqual(tuning.customerLetters.Length, kitchen.openOrders, "a letter per waiting customer");
        Assert.AreEqual(kitchen.openOrders, Enumerable.Range(0, kitchen.openOrders).Select(tuning.LetterOf).Distinct().Count());
    }
}
