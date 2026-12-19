using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

/// <summary>
/// Story 018: a shift has a fixed clock; three customers wait at once, each with their own order; the driver chooses whom
/// to serve; a customer who waits too long leaves; points earn the stars. Plays the Game scene: pizzas are boxed through
/// the kitchen's own actions and the truck is put in a customer's zone.
/// </summary>
public class ShiftTests : RunFixture
{
    // Boxes a pizza of this recipe, as the cook would at the rack
    private void Box(Recipe recipe)
    {
        KitchenItem pizza = KitchenItem.NewBase();
        foreach (Ingredient topping in recipe.toppings) pizza.AddTopping(topping);
        pizza.CookSeconds = Kitchen.Tuning.bakeTime;
        Vector2 at = Kitchen.Rack.Footprint.center;
        Kitchen.AddLoose(new LooseItem(pizza, new Vector3(at.x, 0f, at.y), Vector3.zero));
        Act("Pick up Pizza", at);
        Act("Box it", at);
        Assert.IsNull(Kitchen.Held);
    }

    private Recipe RecipeOf(int slot) => Kitchen.Orders.Orders[Run.OrderOf(slot)].Recipe;

    private void BoxFor(int slot) => Box(RecipeOf(slot));

    private void Act(string prompt, Vector2 cook)
    {
        KitchenAction? action = Kitchen.Plan(cook);
        Assert.AreEqual(prompt, action?.Label);
        action.Value.Run();
    }

    private void PutTruckAt(Vector2 spot)
    {
        Truck.SetLocalVelocity(0f, 0f);
        Truck.Shift(new Vector3(spot.x - Truck.Position.x, 0f, spot.y - Truck.Position.z));
    }

    // Away from every customer's zone
    private void PutTruckAway()
    {
        Vector2 start = new Vector2(Truck.Position.x, Truck.Position.z);
        for (int tries = 0; tries < 20; tries++)
        {
            Vector2 spot = start + new Vector2(tries * 13f, tries * 7f);
            if (Enumerable.Range(0, Run.CustomerCount).All(s => Vector2.Distance(Run.SpotOf(s), spot) > Run.Tuning.zoneRadius * 2f))
            {
                PutTruckAt(spot);
                return;
            }
        }
        Assert.Fail("no spot away from the customers");
    }

    // Boxes the customer's pizza (unless one is in the rack already), drives into their zone, waits for the hand-over, and drives away
    private IEnumerator Deliver(int slot)
    {
        int done = Run.Delivered;
        if (!Run.IsReady(slot)) BoxFor(slot);
        PutTruckAt(Run.SpotOf(slot));
        for (int i = 0; i < 10 && Run.Delivered == done; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(done + 1, Run.Delivered, "delivered");
        PutTruckAway();
    }

    private IEnumerator ToTheEnd()
    {
        float until = Time.realtimeSinceStartup + Run.TimeLeft + 10f;
        while (Run.State == RunState.Running && Time.realtimeSinceStartup < until) yield return null;
        yield return null;
        Assert.AreNotEqual(RunState.Running, Run.State, "the shift ended");
        Assert.AreEqual(0f, Run.TimeLeft);
        Assert.IsTrue(Truck.ControlLocked);
    }

    private static string[] Texts<T>() where T : MonoBehaviour =>
        Object.FindFirstObjectByType<T>().GetComponent<UIDocument>().rootVisualElement.Query<Label>()
            .Where(l => l.resolvedStyle.display != DisplayStyle.None && Shown(l)).ToList().Select(l => l.text).ToArray();

    private static bool Shown(VisualElement e)
    {
        for (; e != null; e = e.parent)
            if (e.resolvedStyle.display == DisplayStyle.None) return false;
        return true;
    }

    // Two waiting customers who want different pizzas
    private (int, int) TwoDifferentCustomers()
    {
        for (int a = 0; a < Run.CustomerCount; a++)
            for (int b = 0; b < Run.CustomerCount; b++)
                if (a != b && RecipeOf(a).name != RecipeOf(b).name) return (a, b);
        Assert.Fail("every customer wants the same pizza");
        return (0, 0);
    }

    [UnityTest]
    public IEnumerator AShift_DeliversToTheChosenCustomer_ScoresStarsAndEnds()
    {
        yield return StartShift(30f, 150, 250, 350);
        List<int> stars = new List<int>();
        List<int> points = new List<int>();
        Run.OnStarEarned += stars.Add;
        Run.OnDelivered += (slot, p) => points.Add(p);
        Customer[] all = Object.FindObjectsByType<Customer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.AreEqual(3, Run.CustomerCount);
        Assert.AreEqual(3, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Beacon ")), "a beacon per customer");
        float clock = Run.TimeLeft;
        Assert.That(clock, Is.InRange(29f, 30f));
        int[] order = { 2, 0, 1, 2, 1 };
        for (int n = 0; n < order.Length; n++)
        {
            int slot = order[n];
            int[] others = Enumerable.Range(0, 3).Where(s => s != slot).Select(Run.OrderOf).ToArray();
            Vector2 oldSpot = Run.SpotOf(slot);
            if (n > 0) yield return new WaitForSeconds(1.5f);   // the pace of real play, give or take: stops are 160 m apart
            yield return Deliver(slot);
            Assert.Less(Run.TimeLeft, clock, "a delivery adds no time");
            clock = Run.TimeLeft;
            Assert.AreEqual(3, Kitchen.Orders.Open.Count);
            Assert.AreEqual(4 + n, Kitchen.Orders.Orders.Count, "a new order came in");
            CollectionAssert.AreEqual(others, Enumerable.Range(0, 3).Where(s => s != slot).Select(Run.OrderOf).ToArray(), "the other customers keep their orders");
            Assert.AreEqual(Kitchen.Orders.Open[slot], Run.OrderOf(slot), "the new customer has the new order");
            Assert.GreaterOrEqual(Vector2.Distance(oldSpot, Run.SpotOf(slot)), Run.Tuning.minLegDistance * 0.9f, "the new customer is not a free hop from where the truck was");
            Assert.AreEqual(all.Length, Object.FindObjectsByType<Customer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "customers are reused");
            for (int s = 0; s < 3; s++)
            {
                Customer waiting = Run.CustomerAt(s);
                Assert.IsTrue(waiting.IsWaiting && waiting.gameObject.activeInHierarchy, "customer " + s + " waits");
                Vector2 at = new Vector2(waiting.transform.position.x, waiting.transform.position.z);
                Assert.Less(Vector2.Distance(at, Run.SpotOf(s)), 15f, "customer " + s + " stands at their stop");
            }
        }
        CollectionAssert.AreEqual(Enumerable.Repeat(100, order.Length), points, "delivered at once: the most points");
        Assert.AreEqual(500, Run.Score);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, stars);
        yield return ToTheEnd();
        Assert.AreEqual(RunState.Finished, Run.State);
        string[] end = Texts<EndScreen>();
        Assert.IsTrue(end.Any(t => t.Contains("500 points") && t.Contains("every star")), string.Join(" | ", end));
        Assert.IsTrue(end.Any(t => t.Contains("Pizzas delivered: 5") && t.Contains("orders lost: 0")));
        int orders = Kitchen.Orders.Orders.Count;
        BoxFor(0);
        PutTruckAt(Run.SpotOf(0));
        for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(5, Run.Delivered, "nothing is delivered after the end");
        Assert.AreEqual(orders, Kitchen.Orders.Orders.Count);
    }

    [UnityTest]
    public IEnumerator AnotherCustomersPizza_IsNotHandedOver()
    {
        yield return StartShift(30f, 1000, 2000, 3000);
        (int mine, int other) = TwoDifferentCustomers();
        PutTruckAt(Run.SpotOf(other));
        for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
        Assert.IsTrue(Run.WaitingForPizza, "an empty rack");
        yield return null;
        Assert.Contains("NO PIZZA IN THE RACK!", Texts<DeliveryHud>());

        BoxFor(mine);
        for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(0, Run.Delivered, "the customer waits");
        Assert.AreEqual(other, Run.ZoneSlot);
        Assert.IsTrue(Run.WrongPizza);
        Assert.AreEqual(1, Kitchen.BoxesInRack, "the box stays in the rack");
        yield return null;
        Assert.Contains("NOT THEIR PIZZA!", Texts<DeliveryHud>());

        PutTruckAt(Run.SpotOf(mine));
        for (int i = 0; i < 5 && Run.Delivered == 0; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, Run.Delivered, "the right customer gets it");
        Assert.AreEqual(0, Kitchen.BoxesInRack);
    }

    [UnityTest]
    public IEnumerator ACustomerWhoWaitsTooLong_Leaves_AndTheOrderCostsPoints()
    {
        yield return StartShift(30f, 3f, new[] { 1000, 2000, 3000 });
        List<(int slot, int points)> lost = new List<(int, int)>();
        (int served, int spare) = TwoDifferentCustomers();
        Customer leaving = Run.CustomerAt(spare);
        bool leftWaiting = true;
        Run.OnOrderLost += (slot, p) =>
        {
            lost.Add((slot, p));
            if (slot == spare && lost.Count <= 2) leftWaiting = leaving.IsWaiting;
        };
        Recipe spareRecipe = RecipeOf(spare);
        yield return Deliver(served);
        int earned = Run.Score;
        Assert.That(earned, Is.InRange(80, 100), "delivered almost at once");
        BoxFor(spare);   // boxed, never delivered: it stays in the rack when its customer leaves

        // The beacons blink: the whole wait is under the blink time
        Renderer beam = GameObject.Find("Beacon " + Run.Tuning.LetterOf(spare)).GetComponentsInChildren<Renderer>()[0];
        HashSet<bool> seen = new HashSet<bool>();
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            seen.Add(beam.enabled);
            yield return null;
        }
        Assert.AreEqual(2, seen.Count, "the beacon blinks");

        float until = Time.realtimeSinceStartup + 6f;
        while (lost.Count < 2 && Time.realtimeSinceStartup < until) yield return null;
        Assert.AreEqual(2, lost.Count, "the two customers not served gave up");
        CollectionAssert.AreEquivalent(Enumerable.Range(0, 3).Where(s => s != served), lost.Select(l => l.slot));
        Assert.IsTrue(lost.All(l => l.points == 30));
        Assert.AreEqual(earned - 60, Run.Score);
        Assert.AreEqual(2, Run.Lost);
        Assert.IsFalse(leftWaiting, "the customer who gave up walks off");
        Assert.AreNotSame(leaving, Run.CustomerAt(spare), "someone else waits there now");
        Assert.AreEqual(3, Kitchen.Orders.Open.Count, "new customers came");
        Assert.IsTrue(Enumerable.Range(0, 3).All(s => Run.CustomerAt(s).IsWaiting));
        Assert.AreEqual(1, Kitchen.BoxesInRack, "the box made for the lost order stays in the rack");
        Assert.AreEqual(2, Kitchen.Orders.Orders.Count(o => o.Status == OrderStatus.Lost));
        yield return null;
        Assert.Contains("ORDER LOST!", Texts<DeliveryHud>());
        Assert.Contains("-30", Texts<DeliveryHud>());

        // A late delivery earns fewer points: the next customer to give up costs the rest, but never below 0
        int slot = Enumerable.Range(0, 3).OrderBy(s => Run.WaitLeft(s)).First();
        while (Run.WaitLeft(slot) > 1.5f) yield return null;
        float waitBefore = Run.WaitLeft(slot);
        List<int> points = new List<int>();
        Run.OnDelivered += (s, p) => points.Add(p);
        if (RecipeOf(slot).name != spareRecipe.name) BoxFor(slot);
        PutTruckAt(Run.SpotOf(slot));
        for (int i = 0; i < 10 && points.Count == 0; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, points.Count, "delivered late");
        Assert.That(points[0], Is.InRange(RunStats.DeliveryPoints(waitBefore - 0.3f, 3f, 40, 100, 5), RunStats.DeliveryPoints(waitBefore, 3f, 40, 100, 5)));
        Assert.Less(points[0], 100);
        PutTruckAway();
        until = Time.realtimeSinceStartup + 10f;
        while (Run.Score > 0 && Time.realtimeSinceStartup < until) yield return null;
        Assert.AreEqual(0, Run.Score, "lost orders took every point");
        int lostAtZero = Run.Lost;
        until = Time.realtimeSinceStartup + 5f;
        while (Run.Lost == lostAtZero && Time.realtimeSinceStartup < until) yield return null;
        Assert.Greater(Run.Lost, lostAtZero);
        Assert.AreEqual(0, Run.Score, "the score never goes below 0");
    }

    [UnityTest]
    public IEnumerator AShiftWithoutAStar_IsLost_AndSaysWhatTheFirstNeeded()
    {
        yield return StartShift(3f, 200, 300, 400);
        yield return Deliver(0);
        yield return ToTheEnd();
        Assert.AreEqual(RunState.TimedOut, Run.State);
        string[] texts = Texts<EndScreen>();
        Assert.IsTrue(texts.Contains("TIME'S UP!"));
        Assert.IsTrue(texts.Any(t => t.Contains("100 points") && t.Contains("next star at 200")), string.Join(" | ", texts));
        Assert.IsTrue(texts.Any(t => t.Contains("Pizzas delivered: 1") && t.Contains("orders lost: 0")));
    }

    [UnityTest]
    public IEnumerator ADeliveryOnTheLastStep_Counts()
    {
        yield return StartShift(3f, 50, 60, 70);
        BoxFor(0);
        while (Run.TimeLeft > Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
        Assert.AreEqual(RunState.Running, Run.State);
        PutTruckAt(Run.SpotOf(0));
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, Run.Delivered);
        Assert.AreEqual(RunState.Finished, Run.State);
    }

    [UnityTest]
    public IEnumerator TheSameSeed_GivesTheSameCustomersAndOrders_SpreadOut()
    {
        yield return StartRun();
        Vector2[] spots = Enumerable.Range(0, 3).Select(Run.SpotOf).ToArray();
        string[] pizzas = Enumerable.Range(0, 3).Select(s => RecipeOf(s).name).ToArray();
        yield return StartRun();
        CollectionAssert.AreEqual(spots, Enumerable.Range(0, 3).Select(Run.SpotOf).ToArray());
        CollectionAssert.AreEqual(pizzas, Enumerable.Range(0, 3).Select(s => RecipeOf(s).name).ToArray());
        for (int a = 0; a < 3; a++)
            for (int b = a + 1; b < 3; b++)
                Assert.GreaterOrEqual(Vector2.Distance(spots[a], spots[b]), Run.Tuning.minCustomerGap, "customers " + a + " and " + b);
    }

    [UnityTest]
    public IEnumerator TheBoard_ShowsOneRowPerCustomer_AndMarksANewOne()
    {
        yield return StartShift(20f, 1000, 2000, 3000);
        string[] board = Texts<OrderBoard>();
        foreach (string letter in new[] { "A", "B", "C" }) Assert.Contains(letter, board);
        Assert.AreEqual(3, board.Count(t => t == "TO DO"));
        CollectionAssert.DoesNotContain(board, "NEW!");
        for (int n = 0; n < 3; n++)
        {
            yield return Deliver(n);
            yield return null;
            board = Texts<OrderBoard>();
            Assert.Contains("SCORE " + (n + 1) * 100, board);
            Assert.Contains("NEW!", board);
            Assert.AreEqual(3, board.Count(t => t == "TO DO" || t == "NEW!" || t == "BOXED"));
        }
        yield return new WaitForSeconds(1.1f);
        board = Texts<OrderBoard>();
        CollectionAssert.DoesNotContain(board, "NEW!");
        Assert.AreEqual(3, board.Count(t => t == "TO DO"));
    }

    [UnityTest]
    public IEnumerator AnArrow_IsBrightWhenItsCustomersPizzaIsInTheRack()
    {
        yield return StartShift(30f, 1000, 2000, 3000);
        (int ready, int other) = TwoDifferentCustomers();
        BoxFor(ready);
        yield return null;
        yield return null;
        Assert.IsTrue(Run.IsReady(ready));
        Assert.IsFalse(Run.IsReady(other));
        Assert.AreEqual(1f, ArrowOpacity(ready));
        Assert.Less(ArrowOpacity(other), 0.6f);
        Assert.IsTrue(Texts<DeliveryHud>().All(t => !t.StartsWith("NEXT")), "no NEXT hint");
    }

    // The opacity set on the arrow box that holds the pill "<letter>  <n> m"
    private float ArrowOpacity(int slot)
    {
        VisualElement root = Object.FindFirstObjectByType<DeliveryHud>().GetComponent<UIDocument>().rootVisualElement;
        Label pill = root.Query<Label>().Where(l => l.text.StartsWith(Run.Tuning.LetterOf(slot) + "  ") && l.text.EndsWith(" m")).First();
        Assert.IsNotNull(pill, "the arrow of customer " + slot);
        for (VisualElement e = pill; e != null; e = e.parent)
            if (e.style.opacity.keyword == StyleKeyword.Undefined) return e.style.opacity.value;
        return 1f;
    }

    [UnityTest]
    public IEnumerator TheLastSeconds_Tick()
    {
        yield return StartShift(6f, 1, 2, 3);
        // Each sound takes the next of the director's sources. Emptied first: the countdown has left ticks in some of them
        AudioSource[] Ticks() => Object.FindFirstObjectByType<AudioDirector>().GetComponents<AudioSource>().Where(s => s.clip == SfxBank.Get(Sfx.Tick)).ToArray();
        while (Run.TimeLeft > 4.5f) yield return null;
        foreach (AudioSource source in Ticks()) source.clip = null;
        while (Run.TimeLeft > 0.5f) yield return null;
        Assert.AreEqual(4, Ticks().Length, "one tick for each of the seconds 4, 3, 2 and 1");
    }

    // Needs a game view: run without -batchmode. Writes to the folder in SHIFT_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("SHIFT_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no SHIFT_SHOTS folder");
        SceneManager.LoadScene("MainMenu");
        for (int i = 0; i < 12; i++) yield return null;
        Object.FindFirstObjectByType<MainMenuScreen>().SendMessage("DebugShow", "how");
        for (int card = 1; card <= 2; card++)
        {
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Texts<MainMenuScreen>().Contains(card == 1 ? "Two seats, one truck" : "Driver: serve the customers"), "card " + card + " is showing");
            yield return Shot(folder, "08-how-to-play-card-" + card);
            yield return Tap(Kb.enterKey);
        }
        SceneManager.LoadScene("Game");
        yield return new WaitForSeconds(1f);
        yield return Shot(folder, "09-join-screen");

        // A short shift that ends without a star, with an order about to be lost and a wrong pizza on the way
        yield return StartShift(40f, 25f, new[] { 300, 450, 600 });
        yield return new WaitForSeconds(1.5f);
        yield return Shot(folder, "01-start-of-the-shift");
        (int mine, int other) = TwoDifferentCustomers();
        BoxFor(mine);
        yield return new WaitForSeconds(0.5f);
        yield return Shot(folder, "02-one-pizza-ready-bright-arrow");
        PutTruckAt(Run.SpotOf(other));
        yield return new WaitForSeconds(0.6f);
        yield return Shot(folder, "03-not-their-pizza");
        PutTruckAway();
        PutTruckAt(Run.SpotOf(mine));   // their pizza is already in the rack
        for (int i = 0; i < 10 && Run.Delivered == 0; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, Run.Delivered);
        PutTruckAway();
        while (Enumerable.Range(0, 3).Min(s => Run.WaitLeft(s)) > 6f) yield return null;
        yield return Shot(folder, "04-order-about-to-be-lost");
        while (Run.Lost == 0) yield return null;
        yield return new WaitForSeconds(0.3f);
        yield return Shot(folder, "05-order-lost");
        yield return ToTheEnd();
        yield return new WaitForSeconds(2f);
        yield return Shot(folder, "06-end-without-a-star");

        // A shift with every star: deliveries one after the other, a star earned on the way
        yield return StartShift(60f, 1000f, new[] { 300, 450, 600 });
        for (int n = 0; n < 7; n++)
        {
            yield return Deliver(n % 3);
            if (n == 4)
            {
                yield return new WaitForSeconds(0.3f);
                yield return Shot(folder, "10-second-star");
            }
            if (n == 5)
            {
                // The board with a box on the floor and one in the rack
                BoxFor(0);
                BoxFor(1);
                Kitchen.TakeLastRackBox(out KitchenItem fallen, out Vector3 slotAt);
                Kitchen.AddLoose(new LooseItem(fallen, slotAt, Vector3.zero));
                yield return new WaitForSeconds(1.2f);
                yield return Shot(folder, "11-board-boxed-and-floor");
            }
            yield return new WaitForSeconds(0.5f);
        }
        yield return ToTheEnd();
        yield return new WaitForSeconds(2f);
        yield return Shot(folder, "07-end-with-three-stars");
    }

    private static IEnumerator Shot(string folder, string name)
    {
        string file = System.IO.Path.Combine(folder, name + ".png");
        System.IO.File.Delete(file);
        ScreenCapture.CaptureScreenshot(file);
        // The picture can be taken a few frames late: nothing may change on screen before it is there
        float until = Time.realtimeSinceStartup + 5f;
        while (!System.IO.File.Exists(file) && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsTrue(System.IO.File.Exists(file), name + " was taken");
    }
}
