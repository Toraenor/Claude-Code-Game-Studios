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

    // Story 034: a cold pizza loses up to coldLoss of its points
    [TestCase(120f, 0f, 0.5f, 100)]    // hot
    [TestCase(120f, 1f, 0.5f, 50)]     // cold: half
    [TestCase(120f, 0.5f, 0.5f, 75)]   // half cold: a quarter off
    [TestCase(60f, 1f, 0.5f, 35)]      // 70 points, cold
    [TestCase(0f, 1f, 0.5f, 20)]       // the last second, cold
    [TestCase(120f, 1f, 0f, 100)]      // cooling costs nothing
    [TestCase(120f, 2f, 0.5f, 50)]     // held to cold
    [TestCase(120f, 1f, 1.5f, 0)]      // the loss is held to all of it
    public void DeliveryPoints_ACold_PizzaEarnsLess(float waitLeft, float cold, float coldLoss, int points)
    {
        Assert.AreEqual(points, RunStats.DeliveryPoints(waitLeft, Patience, Min, Max, Step, cold, coldLoss));
    }

    [TestCase(0f, 0f)]
    [TestCase(20f, 0f)]      // still hot at the end of hotSeconds
    [TestCase(30f, 0.25f)]
    [TestCase(40f, 0.5f)]
    [TestCase(60f, 1f)]      // cold
    [TestCase(500f, 1f)]
    [TestCase(-3f, 0f)]
    public void ColdShare_StaysHotThenCoolsInAStraightLine(float age, float cold)
    {
        Assert.AreEqual(cold, RunStats.ColdShare(age, 20f, 40f), 0.0001f);
    }

    [TestCase(19f, 0f)]
    [TestCase(21f, 1f)]
    public void ColdShare_WithNoCoolingTime_GoesColdAtOnce(float age, float cold)
    {
        Assert.AreEqual(cold, RunStats.ColdShare(age, 20f, 0f));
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

    // Story 034: the game's shift has the gang and cooling boxes; the burger prototype keeps its old rules
    [Test]
    public void TheGamesTuning_HasTheGangAndCooling_TheBurgerPrototypeNeither()
    {
        DeliveryTuning game = AssetDatabase.LoadAssetAtPath<DeliveryTuning>("Assets/Data/DeliveryTuning.asset");
        DeliveryTuning burger = AssetDatabase.LoadAssetAtPath<DeliveryTuning>("Assets/Prototypes/BurgerGrill/BurgerDeliveryTuning.asset");
        Assert.IsTrue(game.rivalsOn);
        Assert.Greater(game.coldLoss, 0f);
        Assert.AreEqual(6f, game.parkedSeconds, "a rammer after 6 s parked (the user's call)");
        Assert.LessOrEqual(game.rivalIntervalMin, game.rivalIntervalMax);
        Assert.Greater(game.rivalSpeed, 0f);
        Assert.Greater(game.rammerSpeed, 0f);
        Assert.IsFalse(burger.rivalsOn);
        Assert.AreEqual(0f, burger.coldLoss);
    }
}
