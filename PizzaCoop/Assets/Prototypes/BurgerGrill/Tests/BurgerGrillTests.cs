// PROTOTYPE - NOT FOR PRODUCTION
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Drives the real truck over a real speed bump of the test scene at set speeds, and works the grill with a simulated keyboard.</summary>
public class BurgerGrillTests : InputTestFixture
{
    private Keyboard _kb;
    private BurgerGrill _grill;
    private TruckController _truck;
    private Kitchen _kitchen;

    public override void Setup()
    {
        base.Setup();
        _kb = InputSystem.AddDevice<Keyboard>();
        Time.timeScale = 1f;
    }

    private IEnumerator Load()
    {
        SceneManager.LoadScene("BurgerGrillTest");
        for (int i = 0; i < 12; i++) yield return null;
        _grill = Object.FindFirstObjectByType<BurgerGrill>();
        _truck = Object.FindFirstObjectByType<TruckController>();
        _kitchen = Object.FindFirstObjectByType<Kitchen>();
        Assert.IsNotNull(_grill);
        Assert.IsTrue(_grill.enabled, "the grill found everything it needs");
        Assert.IsTrue(_kitchen.enabled);
    }

    private IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key, int settle = 6)
    {
        Press(key);
        yield return null;
        yield return null;
        Release(key);
        for (int i = 0; i < settle; i++) yield return null;
    }

    private void LoadCookedOnOneSide()
    {
        for (int i = 0; i < _grill.Slots.Length; i++)
        {
            _grill.Slots[i] = _grill.NewPatty();
            _grill.Slots[i].Tick(_grill.Tuning.cookSeconds + 0.1f);
        }
    }

    // Puts the truck before a bump that lies across its heading and holds the speed until both axles are over it
    private IEnumerator CrossABump(float speed, float[] jolt, System.Action justBefore = null)
    {
        SpeedBump bump = Object.FindObjectsByType<SpeedBump>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(b => Mathf.Abs(b.transform.forward.z) > 0.9f)
            .OrderBy(b => b.Origin.x * 1000f + b.Origin.y).First();
        bool crashed = false;
        _truck.OnHit += h => crashed |= h.IsCrash;
        _truck.Shift(new Vector3(bump.Origin.x - _truck.Position.x, 0f, bump.Origin.y - 12f - _truck.Position.z));
        for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
        LoadCookedOnOneSide();
        float end = bump.Origin.y + 8f;
        for (int i = 0; i < 600 && _truck.Position.z < end; i++)
        {
            if (justBefore != null && _truck.Position.z > bump.Origin.y - 6f) { justBefore(); justBefore = null; }
            _truck.SetLocalVelocity(speed, 0f);
            yield return new WaitForFixedUpdate();
            jolt[0] = Mathf.Max(jolt[0], _truck.VelocityDeltaLocal.y);
        }
        Assert.IsFalse(crashed, "the approach must be clear for the measure to mean anything");
    }

    [UnityTest]
    public IEnumerator SpeedSweep_LogsWhatEachSpeedDoes()
    {
        yield return Load();
        Debug.Log("SWEEP bumps in the city: " + Object.FindObjectsByType<SpeedBump>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length);
        foreach (float speed in new[] { 4f, 8f, 10f, 12f, 14f, 16f, 18f, 20f, 22f, 24f, 27f, 30f, 34f })
        {
            yield return Load();
            float[] jolt = new float[1];
            yield return CrossABump(speed, jolt);
            Debug.Log($"SWEEP {speed * 3.6f:0} km/h jolt {jolt[0]:0.00} flips {_grill.BumpFlips} lost {_grill.Lost} banner '{_grill.Banner}'");
        }
    }

    [UnityTest]
    public IEnumerator SlowBump_DoesNotFlip()
    {
        yield return Load();
        yield return CrossABump(8f, new float[1]);
        Assert.AreEqual(0, _grill.BumpFlips);
        Assert.AreEqual(0, _grill.Lost);
        StringAssert.StartsWith("TOO SLOW", _grill.Banner);
    }

    [UnityTest]
    public IEnumerator GoodBump_FlipsAllOnce_TheRearAxleDoesNotFlipThemBack()
    {
        yield return Load();
        yield return CrossABump(18f, new float[1]);
        Assert.AreEqual(4, _grill.BumpFlips);
        Assert.AreEqual(0, _grill.Lost);
        Assert.IsTrue(_grill.Slots.All(p => p != null && p.Down == 1));
        StringAssert.StartsWith("PERFECT FLIP x4", _grill.Banner);
    }

    [UnityTest]
    public IEnumerator FastBump_ThrowsPattiesOff()
    {
        yield return Load();
        yield return CrossABump(33f, new float[1]);
        Assert.Greater(_grill.Lost, 0);
        StringAssert.StartsWith("TOO FAST", _grill.Banner);
    }

    [UnityTest]
    public IEnumerator CrazyBump_LosesHalfThePatties_NeverMore()
    {
        yield return Load();
        yield return CrossABump(42f, new float[1]);
        Assert.AreEqual(2, _grill.Lost);
        Assert.AreEqual(2, _grill.Slots.Count(p => p != null));
    }

    private IEnumerator StartRun()
    {
        yield return Load();
        yield return Tap(_kb.spaceKey);
        yield return Tap(_kb.spaceKey);
        yield return Tap(_kb.enterKey);
        float until = Time.realtimeSinceStartup + 10f;
        while (_truck.ControlLocked && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsFalse(_truck.ControlLocked, "the run started");
    }

    // Where the cook stands to work at a station on the left, or at the counter
    private static readonly Vector2 AtGrill = new Vector2(-0.35f, -1.06f), AtCrate = new Vector2(-0.35f, -1.62f), AtCounter = new Vector2(0.2f, -0.6f);

    private IEnumerator Stand(Vector2 at)
    {
        _kitchen.Cook.transform.localPosition = new Vector3(at.x, 0f, at.y);
        yield return null;
        yield return null;
    }

    // Presses act and checks the prompt that was showing
    private IEnumerator Do(string prompt)
    {
        Assert.AreEqual(prompt, _grill.Shown?.Label);
        Assert.IsNotNull(_grill.Shown?.Run, "'" + prompt + "' does something");
        yield return Tap(ActKey());
    }

    private IEnumerator TakePatties(int count)
    {
        yield return Stand(AtCrate);
        for (int i = 0; i < count; i++) yield return Do("Take a patty");
    }

    private GrillPatty CookedPatty()
    {
        GrillPatty p = _grill.NewPatty();
        p.Tick(_grill.Tuning.cookSeconds);
        p.Flip(0f);
        p.Tick(_grill.Tuning.cookSeconds);
        Assert.IsTrue(p.Ready);
        return p;
    }

    private KitchenItem CookedPile(int count) => _grill.Stacks.NewItem(Enumerable.Range(0, count).Select(_ => CookedPatty()).ToList());

    [UnityTest]
    public IEnumerator FourPatties_FromTheCrateToAPizza_WithTheActButton()
    {
        yield return StartRun();
        yield return TakePatties(4);
        Assert.AreEqual(4, _grill.Stacks.Held.Count);

        yield return Stand(AtGrill);
        yield return Do("Put them on the grill");
        Assert.IsNull(_kitchen.Held);
        Assert.AreEqual(4, _grill.Slots.Count(p => p != null));
        Assert.AreEqual(1, _grill.Slots.Select(p => p.SecondsOf(0)).Distinct().Count(), "all four cook in step");

        foreach (GrillPatty p in _grill.Slots) { p.Tick(_grill.Tuning.cookSeconds); p.Flip(0f); p.Tick(_grill.Tuning.cookSeconds); }
        yield return null;
        yield return null;
        yield return Do("Take the patties");
        Assert.AreEqual(4, _grill.Stacks.Held.Count);
        Assert.IsTrue(_grill.Slots.All(p => p == null));

        LooseItem pizza = new LooseItem(KitchenItem.NewBase(), new Vector3(0.81f, 0.85f, -0.6f), Vector3.zero);
        _kitchen.AddLoose(pizza);
        yield return Stand(AtCounter);
        yield return Do("Add a patty");
        Assert.IsTrue(pizza.Item.HasTopping(Ingredient.Pepperoni));
        Assert.AreEqual(1, _grill.Served);
        Assert.AreEqual(3, _grill.Stacks.Held.Count, "one press, one patty");

        yield return Do("Put them down");
        Assert.IsNull(_kitchen.Held);
        LooseItem pile = _kitchen.Loose.Single(l => _grill.Stacks.Of(l.Item) != null);
        Assert.Greater(Vector2.Distance(new Vector2(pile.Position.x, pile.Position.z), new Vector2(pizza.Position.x, pizza.Position.z)), 0.3f, "beside the pizza, not on it");
    }

    [UnityTest]
    public IEnumerator FlipByHand_TurnsOnePatty_AndHoldsTheCook()
    {
        yield return StartRun();
        LoadCookedOnOneSide();
        yield return Stand(AtGrill);
        yield return Do("Flip one by hand");
        Assert.IsTrue(_kitchen.Cook.ControlLocked, "the cook is busy");
        yield return new WaitForSeconds(_grill.Tuning.handFlipSeconds + _grill.Tuning.flipSeconds + 0.3f);
        Assert.AreEqual(1, _grill.HandFlips);
        Assert.AreEqual(1, _grill.Slots.Count(p => p.Down == 1));
        Assert.IsFalse(_kitchen.Cook.ControlLocked, "the cook can move again");
    }

    [UnityTest]
    public IEnumerator FullHandsAtTheCrate_OnePressTooMany_DoesNotBinThePile()
    {
        yield return StartRun();
        yield return TakePatties(_grill.Tuning.stackSize);
        Assert.Less(Vector2.Distance(AtCrate, new Vector2(-0.66f, -1.875f)), _kitchen.Tuning.reach, "the trash is within reach here");
        Assert.IsNull(_grill.Shown?.Run);
        yield return Tap(ActKey());
        Assert.AreEqual(_grill.Tuning.stackSize, _grill.Stacks.Held.Count);
    }

    [UnityTest]
    public IEnumerator RawPatties_DoNotGoOnAPizza()
    {
        yield return StartRun();
        yield return TakePatties(2);
        LooseItem pizza = new LooseItem(KitchenItem.NewBase(), new Vector3(0.81f, 0.85f, -0.6f), Vector3.zero);
        _kitchen.AddLoose(pizza);
        yield return Stand(AtCounter);
        yield return Do("Put them down");
        Assert.IsFalse(pizza.Item.HasTopping(Ingredient.Pepperoni));
    }

    [UnityTest]
    public IEnumerator CookedPile_OnTheCounter_NeverBurns_AndCanBePickedUp()
    {
        yield return StartRun();
        _grill.Stacks.Hold(CookedPile(3));
        yield return Stand(AtCounter);
        yield return Do("Put them down");
        GrillPatty resting = _grill.Stacks.Of(_kitchen.Loose.Single(l => _grill.Stacks.Of(l.Item) != null).Item)[0];
        float heat = resting.SecondsOf(resting.Down);
        yield return new WaitForSeconds(3f);
        Assert.AreEqual(heat, resting.SecondsOf(resting.Down), "no heat on the counter");
        yield return Stand(AtCounter);
        yield return Do("Pick up the patties");
        Assert.AreEqual(3, _grill.Stacks.Held.Count);
        Assert.IsTrue(_grill.Stacks.Held.All(p => p.Ready));
    }

    [UnityTest]
    public IEnumerator AHit_TakesPattiesOffThePile_NotTheWholePile()
    {
        foreach (bool held in new[] { true, false })
        {
            yield return StartRun();
            KitchenItem pile = CookedPile(4);
            if (held) _grill.Stacks.Hold(pile);
            else _kitchen.AddLoose(new LooseItem(pile, Resting, Vector3.zero));
            yield return null;
            _kitchen.Physics.Knock(0f, Vector3.zero);
            Assert.AreEqual(3, _grill.Stacks.Of(pile).Count, "a weak hit takes a quarter");
            yield return new WaitForSeconds(_kitchen.Physics.Tuning.exitSeconds + 0.1f);
            Assert.IsTrue(_kitchen.Physics.Lost.Pieces.Single().Outside, "it went out of the window");
            _kitchen.Physics.Knock(1f, Vector3.zero);
            Assert.AreEqual(2, _grill.Stacks.Of(pile).Count, "a third is all that half of three allows");
            Assert.AreEqual(held, _kitchen.Held == pile);
        }
    }

    // Where the cook puts a pile down
    private Vector3 Resting => new Vector3(0.5f + _grill.Tuning.restInset, 0.85f, -0.6f);

    // Drives at a steady speed with the steering held, the way a player turns, and says if the pile on the counter fell
    private IEnumerator Turn(float speed, string side, bool[] fell)
    {
        yield return StartRun();
        UnityEngine.InputSystem.Controls.KeyControl key = side == "left" ? _kb.leftArrowKey : _kb.rightArrowKey;
        bool crashed = false;
        _truck.OnHit += h => crashed |= h.IsCrash;
        for (int i = 0; i < 10; i++) { _truck.SetLocalVelocity(speed, 0f); yield return new WaitForFixedUpdate(); }
        _kitchen.AddLoose(new LooseItem(CookedPile(4), Resting, Vector3.zero));
        Press(key);
        float turned = _truck.Heading;
        float most = 0f;
        for (int i = 0; i < 50 && !crashed; i++)
        {
            _truck.SetLocalVelocity(speed, _truck.LateralSpeed);
            yield return new WaitForFixedUpdate();
            if (!crashed) most = Mathf.Max(most, _kitchen.Physics.Felt);
        }
        Release(key);
        for (int i = 0; i < 30 && !crashed; i++) { _truck.SetLocalVelocity(speed, _truck.LateralSpeed); yield return new WaitForFixedUpdate(); }
        fell[0] = !_kitchen.Loose.Any(l => _grill.Stacks.Of(l.Item)?.Count == 4 && l.Position.y > 0.8f);
        Debug.Log($"TURN {side} {speed * 3.6f:0} km/h: turned {(_truck.Heading - turned) * Mathf.Rad2Deg:0} deg, push {most:0.0}, {(fell[0] ? "fell" : "stayed")}{(crashed ? ", CRASHED" : "")}");
        if (crashed) fell[0] = false;   // a crash may take some, a turn may not
    }

    // Only obstacles and crashes cost the cook anything, never the steering
    [UnityTest]
    public IEnumerator Turning_NeverTakesAPileOffTheCounter()
    {
        bool[] fell = new bool[1];
        foreach (string side in new[] { "right", "left" })
            foreach (float speed in new[] { 7f, 10f, 18f, 26f })
            {
                yield return Turn(speed, side, fell);
                Assert.IsFalse(fell[0], side + " at " + speed * 3.6f + " km/h");
            }
    }

    // Measured, not decided: does the bump that flips the patties also cost the pile that is resting or carried?
    [UnityTest]
    public IEnumerator BumpSweep_LogsWhatHappensToPilesOffTheGrill()
    {
        foreach (float speed in new[] { 14f, 16f, 20f, 24f, 27f, 30f })
            foreach (bool held in new[] { false, true })
            {
                yield return StartRun();
                yield return CrossABump(speed, new float[1], () =>
                {
                    if (held) _grill.Stacks.Hold(CookedPile(4));
                    else _kitchen.AddLoose(new LooseItem(CookedPile(4), Resting, Vector3.zero));
                });
                for (int i = 0; i < 20; i++) { _truck.SetLocalVelocity(speed, 0f); yield return new WaitForFixedUpdate(); }
                int left = _kitchen.Held != null ? _grill.Stacks.Held.Count : _kitchen.Loose.Where(l => l.Position.y > 0.8f).Sum(l => _grill.Stacks.Of(l.Item)?.Count ?? 0);
                Debug.Log($"PILE {speed * 3.6f:0} km/h {(held ? "in hand" : "on counter")}: {left} of 4 left; flips {_grill.BumpFlips} lost off the grill {_grill.Lost}");
            }
    }

    // Needs a game view: run without -batchmode. Writes to the folder in BURGER_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("BURGER_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no BURGER_SHOTS folder");
        yield return StartRun();
        yield return new WaitForSeconds(5f);
        yield return TakePatties(3);
        yield return Shot(folder, "1-raw-pile-at-the-crate");
        yield return Do("Take a patty");
        yield return Stand(AtGrill);
        yield return Shot(folder, "2-raw-pile-at-the-grill");
        yield return Do("Put them on the grill");
        yield return new WaitForSeconds(_grill.Tuning.cookSeconds + 0.6f);
        yield return Shot(folder, "3-side-one-cooked");
        foreach ((float speed, string name) in new[] { (18f, "good"), (31f, "fast") })
        {
            int before = _grill.BumpFlips + _grill.Lost;
            yield return Stand(AtGrill);
            SpeedBump bump = Object.FindObjectsByType<SpeedBump>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(b => Mathf.Abs(b.transform.forward.z) > 0.9f).OrderBy(b => b.Origin.x * 1000f + b.Origin.y).First();
            _truck.Shift(new Vector3(bump.Origin.x - _truck.Position.x, 0f, bump.Origin.y - 25f - _truck.Position.z));
            LoadCookedOnOneSide();
            for (int i = 0; i < 600 && _grill.BumpFlips + _grill.Lost == before; i++) { _truck.SetLocalVelocity(speed, 0f); yield return new WaitForFixedUpdate(); }
            yield return new WaitForSeconds(0.2f);
            yield return Shot(folder, "4-" + name + "-bump");
            for (int n = 0; n < 4 && name == "fast"; n++)
            {
                for (int i = 0; i < 8; i++) { _truck.SetLocalVelocity(speed, 0f); yield return new WaitForFixedUpdate(); }
                yield return Shot(folder, "5-out-of-the-window-" + n);
            }
            yield return new WaitForSeconds(2.5f);
        }
        _truck.SetLocalVelocity(0f, 0f);
        for (int i = 0; i < _grill.Slots.Length; i++) _grill.Slots[i] = CookedPatty();
        yield return Stand(AtGrill);
        yield return Shot(folder, "6-both-sides-cooked");
        yield return Do("Take the patties");
        _kitchen.AddLoose(new LooseItem(KitchenItem.NewBase(), new Vector3(0.81f, 0.85f, -0.6f), Vector3.zero));
        yield return Stand(AtCounter);
        yield return Shot(folder, "7-cooked-pile-at-a-pizza");
        yield return Do("Add a patty");
        yield return Do("Put them down");
        yield return Stand(new Vector2(-0.1f, -0.2f));
        yield return Shot(folder, "8-pile-resting-on-the-counter");
        _grill.Stacks.Hold(CookedPile(4));
        yield return null;
        _kitchen.Physics.Knock(1f, Vector3.zero);
        yield return new WaitForSeconds(0.25f);
        yield return Shot(folder, "9-half-knocked-loose");
        yield return new WaitForSeconds(0.45f);
        yield return Shot(folder, "10-on-the-road");
    }

    private static IEnumerator Shot(string folder, string name)
    {
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name + ".png"));
        for (int i = 0; i < 3; i++) yield return null;
    }

    private UnityEngine.InputSystem.Controls.KeyControl ActKey()
    {
        InputAction act = Resources.FindObjectsOfTypeAll<InputActionReference>().First(a => a.action != null && a.action.actionMap.name == "Cook" && a.action.name == "Act").action;
        return act.controls.OfType<UnityEngine.InputSystem.Controls.KeyControl>().First(k => k.device == _kb);
    }
}
