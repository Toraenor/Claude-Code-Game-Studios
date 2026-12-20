using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>Base of the tests that play a real run of the Game scene with a simulated keyboard.</summary>
public abstract class RunFixture : InputTestFixture
{
    protected Keyboard Kb;
    protected Kitchen Kitchen;
    protected TruckController Truck;
    protected DeliveryRun Run;
    /// <summary>Crashes since the run started.</summary>
    protected int Crashes;

    /// <summary>The save slots of the test, in memory (story 037): never the player's files.</summary>
    protected MemorySaveSlots Slots;

    private DeliveryTuning _tuning;
    private string _tuningBefore;
    private int _lastSlotBefore;

    public override void Setup()
    {
        base.Setup();
        Kb = InputSystem.AddDevice<Keyboard>();
        // The fixture restarts the input step counter, but the actions remember the step of their last press: without this,
        // a press of an earlier test comes back as "pressed this frame" when the counter reaches that number again
        // Story 019: a map left enabled by an earlier test also stops hearing the new keyboard (the key is down, the action
        // stays Waiting); turning it off and on again hooks it up to this test's input system.
        // Story 020: when the map was enabled before the first fixture of the run (a test run on its own), turning it on
        // again throws instead (its controls belong to the devices from before the fixture). It is then left off: the
        // scene's components turn on the actions they use when they start
        foreach (InputActionAsset asset in Resources.FindObjectsOfTypeAll<InputActionAsset>())
            foreach (InputActionMap map in asset.actionMaps)
            {
                bool on = map.enabled;
                if (on) map.Disable();
                foreach (InputAction action in map.actions) action.Reset();
                if (!on) continue;
                try { map.Enable(); }
                catch (System.IndexOutOfRangeException) { if (map.enabled) map.Disable(); }
            }
        Time.timeScale = 1f;
        // Story 019: a shift's end saves its result; tests keep it in memory and start on the tour's first shift.
        // Story 037: slot 1 is the default slot (the PC's last slot is put back after the test)
        Slots = new MemorySaveSlots();
        SavedProgress.UseFiles(Slots.File);
        ShiftChoice.Clear();
        _lastSlotBefore = PlayerPrefs.GetInt("pr.lastSlot", 0);
        PlayerPrefs.DeleteKey("pr.lastSlot");
    }

    public override void TearDown()
    {
        SavedProgress.UseFiles(null);
        ShiftChoice.Clear();
        if (_lastSlotBefore > 0) PlayerPrefs.SetInt("pr.lastSlot", _lastSlotBefore); else PlayerPrefs.DeleteKey("pr.lastSlot");
        PlayerPrefs.Save();
        if (_tuning != null) JsonUtility.FromJsonOverwrite(_tuningBefore, _tuning);   // the asset outlives the scene
        _tuning = null;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        base.TearDown();
    }

    /// <summary>
    /// Loads the game, joins both seats and waits for the countdown to end. The shift has no rival gang and boxes cost
    /// nothing when they cool (story 034), so a test that parks the truck is not rammed; <see cref="StartShift(System.Action{DeliveryTuning})"/> can turn them on.
    /// </summary>
    protected IEnumerator StartRun()
    {
        yield return LoadGame();
        CalmShift();
        yield return Join();
    }

    /// <summary>
    /// Starts a run with the shift's tuning changed by <paramref name="setup"/> (after the gang and the cooling are turned
    /// off, so it can turn them back on). The tuning asset is put back after the test.
    /// </summary>
    protected IEnumerator StartShift(System.Action<DeliveryTuning> setup)
    {
        yield return LoadGame();
        CalmShift();
        setup(_tuning);
        yield return LoadGame();   // again, so everything that reads the tuning when the scene starts sees the change
        yield return Join();
    }

    // Keeps the tuning to put back, then turns off the gang and the cost of cooling
    private void CalmShift()
    {
        if (_tuning == null)
        {
            _tuning = Run.Tuning;
            _tuningBefore = JsonUtility.ToJson(_tuning);
        }
        _tuning.rivalsOn = false;
        _tuning.coldLoss = 0f;
    }

    private IEnumerator Join()
    {
        foreach (KeyControl key in new[] { Kb.spaceKey, Kb.spaceKey, Kb.enterKey }) yield return Tap(key);
        float until = Time.realtimeSinceStartup + 10f;
        while (Truck.ControlLocked && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsFalse(Truck.ControlLocked, "the run started");
        Crashes = 0;
        Truck.OnHit += h => { if (h.IsCrash) Crashes++; };
    }

    /// <summary>Starts a run with another shift length and star targets (points). The tuning asset is put back after the test.</summary>
    protected IEnumerator StartShift(float seconds, params int[] starPoints) => StartShift(seconds, -1f, starPoints);

    /// <summary>
    /// Starts a run with another shift length, customer wait (left as it is when not above 0) and star targets (points).
    /// The tuning asset is put back after the test.
    /// </summary>
    protected IEnumerator StartShift(float seconds, float patience, int[] starPoints) => StartShift(t =>
    {
        t.shiftSeconds = seconds;
        if (patience > 0f) t.patienceSeconds = patience;
        t.starPoints = starPoints;
    });

    private IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        for (int i = 0; i < 12; i++) yield return null;
        Kitchen = Object.FindFirstObjectByType<Kitchen>();
        Truck = Object.FindFirstObjectByType<TruckController>();
        Run = Object.FindFirstObjectByType<DeliveryRun>();
    }

    protected IEnumerator Tap(KeyControl key)
    {
        Press(key);
        yield return null;
        yield return null;
        Release(key);
        for (int i = 0; i < 6; i++) yield return null;
    }

    // Boxes a pizza of this recipe, as the cook would at the rack
    protected void Box(Recipe recipe)
    {
        KitchenItem pizza = KitchenItem.NewBase();
        foreach (IngredientDefinition topping in recipe.toppings) pizza.AddTopping(topping);
        pizza.CookSeconds = Kitchen.Tuning.bakeTime;
        Vector2 at = Kitchen.Rack.Footprint.center;
        Kitchen.AddLoose(new LooseItem(pizza, new Vector3(at.x, 0f, at.y), Vector3.zero));
        Act("Pick up Pizza", at);
        Act("Box it", at);
        Assert.IsNull(Kitchen.Held);
    }

    protected Recipe RecipeOf(int slot) => Kitchen.Orders.Orders[Run.OrderOf(slot)].Recipe;

    protected void BoxFor(int slot) => Box(RecipeOf(slot));

    protected void Act(string prompt, Vector2 cook)
    {
        KitchenAction? action = Kitchen.Plan(cook);
        Assert.AreEqual(prompt, action?.Label);
        action.Value.Run();
    }

    protected void PutTruckAt(Vector2 spot)
    {
        Truck.SetLocalVelocity(0f, 0f);
        Truck.Shift(new Vector3(spot.x - Truck.Position.x, 0f, spot.y - Truck.Position.z));
    }

    // Away from every customer's zone
    protected void PutTruckAway()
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
    protected IEnumerator Deliver(int slot)
    {
        int done = Run.Delivered;
        if (!Run.IsReady(slot)) BoxFor(slot);
        PutTruckAt(Run.SpotOf(slot));
        for (int i = 0; i < 10 && Run.Delivered == done; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(done + 1, Run.Delivered, "delivered");
        PutTruckAway();
    }

    protected static string[] Texts<T>() where T : MonoBehaviour =>
        Object.FindFirstObjectByType<T>().GetComponent<UIDocument>().rootVisualElement.Query<Label>()
            .Where(l => l.resolvedStyle.display != DisplayStyle.None && Shown(l)).ToList().Select(l => l.text).ToArray();

    protected static bool Shown(VisualElement e)
    {
        for (; e != null; e = e.parent)
            if (e.resolvedStyle.display == DisplayStyle.None) return false;
        return true;
    }

    protected static IEnumerator Shot(string folder, string name)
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
