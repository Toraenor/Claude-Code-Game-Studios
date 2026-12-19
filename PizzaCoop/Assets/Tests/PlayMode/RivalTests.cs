using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Story 034: keep the truck moving. Boxes cool and a cold pizza earns less; with the rival gang on, a thief steals an order
/// it reaches first and gives up when the order is delivered or lost first, and a truck parked outside every customer's zone
/// draws a rammer that crashes into it and gives up when the truck drives off. Plays the Game scene.
/// </summary>
public class RivalTests : RunFixture
{
    private static readonly int[] FarStars = { 1000, 2000, 3000 };

    // A long shift with the gang on: one thief at firstThief seconds (no second one), and a rammer only when asked
    private IEnumerator StartGang(float firstThief, float thiefSpeed, float parkedSeconds = 1000f, float rammerSpeed = 15f, float rammerStart = 40f)
    {
        yield return StartShift(t =>
        {
        t.shiftSeconds = 90f;
        t.starPoints = FarStars;
        t.rivalsOn = true;
        t.firstRivalSeconds = firstThief;
        t.rivalIntervalMin = t.rivalIntervalMax = 1000f;
        t.rivalSpeed = thiefSpeed;
        t.rivalStartDistance = 120f;
        t.parkedSeconds = parkedSeconds;
        t.rammerSpeed = rammerSpeed;
        t.rammerStartDistance = rammerStart;
        });
        yield return GangOut();
    }

    // The gang is made on the shift's first physics step, a moment after the countdown
    private IEnumerator GangOut()
    {
        yield return Until(() => Run.Gang != null, 2f, "the gang is out");
    }

    private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
    {
        float until = Time.time + seconds;
        while (!done() && Time.time < until) yield return null;
        Assert.IsTrue(done(), what);
    }

    [UnityTest]
    public IEnumerator AThief_ThatReachesTheCustomerFirst_StealsTheOrder()
    {
        yield return StartGang(3f, 30f);
        yield return Deliver(0);   // points for the theft to take
        int sentFor = -1;
        Run.OnThiefSent += slot => sentFor = slot;

        yield return Until(() => Run.Gang.Thief != null, 6f, "a thief set off");
        int target = Run.ThiefTarget;
        Assert.AreEqual(target, sentFor);
        float trip = Run.Tuning.rivalStartDistance / Run.Tuning.rivalSpeed;
        for (int slot = 0; slot < Run.CustomerCount; slot++)
            if (Run.WaitLeft(slot) > trip)
                Assert.GreaterOrEqual(Run.WaitLeft(slot), Run.WaitLeft(target) - 0.05f, "it went for the order with the least time left");
        yield return null;
        Assert.That(Texts<DeliveryHud>(), Has.Member("RIVAL AFTER " + Run.Tuning.LetterOf(target) + "!"));
        Assert.That(Texts<DeliveryHud>().Any(t => t.StartsWith("RIVAL  ")), "the van has its own arrow");
        Assert.That(Texts<OrderBoard>(), Has.Member("RIVAL!"));
        int order = Run.OrderOf(target);
        int score = Run.Score;

        yield return Until(() => Run.Lost == 1, 20f, "the order was stolen");
        Assert.IsTrue(Run.LastLossStolen);
        Assert.AreEqual(score - Run.Tuning.lostOrderPoints, Run.Score);
        Assert.AreNotEqual(order, Run.OrderOf(target), "a new customer with a new order");
        Assert.IsNull(Run.Gang.Thief);
        Assert.AreEqual(-1, Run.ThiefTarget);
        yield return null;
        Assert.That(Texts<DeliveryHud>(), Has.Member("ORDER STOLEN!"));
    }

    [UnityTest]
    public IEnumerator AThief_GivesUp_WhenTheOrderIsDeliveredFirst()
    {
        yield return StartGang(1f, 2f);
        yield return Until(() => Run.Gang.Thief != null, 5f, "a thief set off");
        TrafficCar van = Run.Gang.Thief;
        yield return Deliver(Run.ThiefTarget);
        yield return new WaitForFixedUpdate();
        Assert.IsNull(Run.Gang.Thief, "it gave up");
        Assert.AreEqual(0, Run.Lost);
        // It drives off, and is only taken off the streets once far from the truck, out of sight
        float away = Vector2.Distance(van.WorldPosition, new Vector2(Truck.Position.x, Truck.Position.z));
        Assert.IsTrue(Run.Gang.VanCount > 0 || away > Run.Tuning.rivalVanishDistance, "it vanished " + away + " m from the truck");
    }

    [UnityTest]
    public IEnumerator AThief_GivesUp_WhenTheOrderExpiresFirst()
    {
        yield return StartShift(t =>
        {
            t.shiftSeconds = 30f;
            t.starPoints = FarStars;
            t.patienceSeconds = 4f;
            t.rivalsOn = true;
            t.firstRivalSeconds = 1f;
            t.rivalIntervalMin = t.rivalIntervalMax = 1000f;
            t.rivalSpeed = 2f;
            t.parkedSeconds = 1000f;
        });
        yield return GangOut();
        PutTruckAway();
        yield return Until(() => Run.Gang.Thief != null, 5f, "a thief set off");
        yield return Until(() => Run.Lost > 0, 6f, "the orders expired");
        yield return new WaitForFixedUpdate();
        Assert.IsNull(Run.Gang.Thief, "it gave up");
        Assert.IsFalse(Run.LastLossStolen, "lost to the wait, not stolen");
    }

    [UnityTest]
    public IEnumerator AParkedTruck_DrawsARammer_ThatCrashesIntoIt()
    {
        yield return StartGang(1000f, 10f, parkedSeconds: 2f);
        PutTruckAway();
        bool sent = false;
        Run.OnRammerSent += () => sent = true;
        yield return Until(() => sent, 4f, "a rammer set off");
        yield return null;
        Assert.That(Texts<DeliveryHud>(), Has.Member("RIVALS! DON'T PARK!"));
        int crashes = Crashes;
        yield return Until(() => Crashes > crashes, 8f, "it crashed into the truck");
        yield return Until(() => Run.Gang.Rammer == null, 3f, "then it left");
    }

    [UnityTest]
    public IEnumerator ARammer_GivesUp_WhenTheTruckDrivesOff()
    {
        yield return StartGang(1000f, 10f, parkedSeconds: 1f, rammerSpeed: 3f, rammerStart: 120f);
        PutTruckAway();
        yield return Until(() => Run.Gang.Rammer != null, 3f, "a rammer set off");
        Vector2 at = new Vector2(Truck.Position.x, Truck.Position.z);
        PutTruckAt(at + new Vector2(0f, Run.Tuning.rammerGiveUpDistance + 15f));
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsNull(Run.Gang.Rammer, "it gave up");
    }

    [UnityTest]
    public IEnumerator AStopInACustomersZone_NeverDrawsARammer()
    {
        yield return StartGang(1000f, 10f, parkedSeconds: 1f);
        PutTruckAt(Run.SpotOf(0));   // the rack is empty: the truck waits in their zone
        yield return new WaitForSeconds(2.5f);
        Assert.IsTrue(Run.WaitingForPizza);
        Assert.IsNull(Run.Gang.Rammer);
        Assert.AreEqual(0f, Run.Gang.ParkedFor);
    }

    [UnityTest]
    public IEnumerator WithTheGangOff_NoVanAppears()
    {
        yield return StartShift(t =>
        {
            t.shiftSeconds = 30f;
            t.starPoints = FarStars;
            t.firstRivalSeconds = 0.2f;
            t.parkedSeconds = 0.5f;
        });
        PutTruckAway();
        yield return new WaitForSeconds(2f);
        Assert.IsNull(Run.Gang);
        Assert.IsFalse(Object.FindObjectsByType<TrafficCar>(FindObjectsSortMode.None).Any(c => c.name == "Rival van"));
    }

    [UnityTest]
    public IEnumerator AColdPizza_EarnsLess_AndTheRackHandsOverTheOldestBox()
    {
        yield return StartShift(t =>
        {
            t.shiftSeconds = 60f;
            t.starPoints = FarStars;
            t.coldLoss = 0.5f;
            t.hotSeconds = 0.5f;
            t.coolingSeconds = 1f;
        });
        PutTruckAway();
        // Two waiting customers who want the same pizza (orders may repeat a recipe twice): serve until there are
        int a = -1, b = -1;
        for (int n = 0; n < 20 && a < 0; n++)
        {
            for (int i = 0; i < Run.CustomerCount && a < 0; i++)
                for (int j = i + 1; j < Run.CustomerCount && a < 0; j++)
                    if (RecipeOf(i).name == RecipeOf(j).name) { a = i; b = j; }
            if (a < 0) yield return Deliver(n % Run.CustomerCount);
        }
        Assert.GreaterOrEqual(a, 0, "two customers want the same pizza");
        Recipe recipe = RecipeOf(a);
        BoxFor(a);
        yield return new WaitForSeconds(2f);
        BoxFor(b);   // a second, hot box of the same pizza
        yield return null;
        yield return null;
        Assert.That(Texts<OrderBoard>(), Has.Member("COLD!"));
        Assert.AreEqual(1f, Run.ColdShareFor(b), 0.001f, "the box handed over next is the cold one");
        // The rack is hidden under the cab roof from the cook's camera, so the boxes' colours are read here: one gone grey, one not
        Color[] boxColours = Kitchen.GetComponentsInChildren<Transform>().Where(x => x.name == "Box" && x.parent != Kitchen.transform)
            .Select(x => x.GetComponent<Renderer>()).Where(r => r != null).Select(BoxColour).ToArray();
        Color cold = new Color(0.62f, 0.68f, 0.74f);
        Assert.AreEqual(2, boxColours.Length, "two boxes in the rack");
        Assert.AreEqual(1, boxColours.Count(c => Close(c, cold)), "one box has gone the cold grey: " + string.Join(", ", boxColours));

        List<int> points = new List<int>();
        Run.OnDelivered += (slot, p) => points.Add(p);
        float waitBefore = Run.WaitLeft(b);
        DeliveryTuning t = Run.Tuning;
        yield return Deliver(b);
        Assert.AreEqual(1f, Run.LastDeliveryCold, 0.001f, "the oldest box went");
        Assert.That(points[0], Is.InRange(
            RunStats.DeliveryPoints(waitBefore - 0.5f, t.patienceSeconds, t.minPoints, t.maxPoints, t.pointStep, 1f, t.coldLoss),
            RunStats.DeliveryPoints(waitBefore, t.patienceSeconds, t.minPoints, t.maxPoints, t.pointStep, 1f, t.coldLoss)));
        Assert.Less(points[0], t.maxPoints * 0.6f, "about half the points");
        yield return null;
        yield return null;
        Assert.That(Texts<DeliveryHud>(), Has.Member("+" + points[0] + " COLD"));
        Assert.IsTrue(Kitchen.RackHolds(recipe), "the newer box is still in the rack");
        Assert.Less(Kitchen.ColdShareFor(recipe), 0.5f, "and it is still warm");
    }

    private static Color BoxColour(Renderer r)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        return block.GetColor("_BaseColor");
    }

    private static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;

    // Needs a game view: run without -batchmode. Writes to the folder in RIVAL_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("RIVAL_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no RIVAL_SHOTS folder");

        // A thief on its way, then the order it steals
        yield return StartGang(2f, 9f);
        BoxFor(1);
        yield return Until(() => Run.Gang.Thief != null, 5f, "a thief set off");
        yield return new WaitForSeconds(0.4f);
        yield return Shot(folder, "01-rival-after-a-customer");
        yield return new WaitForSeconds(2f);
        yield return Shot(folder, "02-rival-on-its-way");
        yield return Until(() => Run.Lost == 1, 40f, "the order was stolen");
        yield return new WaitForSeconds(0.3f);
        yield return Shot(folder, "03-order-stolen");

        // A rammer comes for the parked truck
        yield return StartGang(1000f, 10f, parkedSeconds: 2f, rammerSpeed: 12f, rammerStart: 60f);
        PutTruckAway();
        yield return Until(() => Run.Gang.Rammer != null, 4f, "a rammer set off");
        yield return new WaitForSeconds(0.3f);
        yield return Shot(folder, "04-rammer-sent");
        int crashes = Crashes;
        yield return Until(() => Run.Gang.Rammer == null || Vector2.Distance(Run.Gang.Rammer.WorldPosition, new Vector2(Truck.Position.x, Truck.Position.z)) < 18f, 10f, "it came close");
        yield return Shot(folder, "05-rammer-coming");
        yield return Until(() => Crashes > crashes, 6f, "it crashed into the truck");
        yield return new WaitForSeconds(0.2f);
        yield return Shot(folder, "06-rammed");

        // A box gone cold: grey in the rack, COLD! on the board, half the points
        yield return StartShift(t =>
        {
            t.shiftSeconds = 60f;
            t.starPoints = FarStars;
            t.coldLoss = 0.5f;
            t.hotSeconds = 1f;
            t.coolingSeconds = 2f;
        });
        PutTruckAway();
        BoxFor(0);
        BoxFor(1);
        yield return new WaitForSeconds(3.5f);
        BoxFor(2);   // a hot one beside them
        yield return new WaitForSeconds(0.5f);
        yield return Shot(folder, "07-cold-boxes-on-the-board-and-in-the-rack");
        yield return Deliver(0);
        yield return new WaitForSeconds(0.2f);
        yield return Shot(folder, "08-cold-delivery-points");
    }
}
