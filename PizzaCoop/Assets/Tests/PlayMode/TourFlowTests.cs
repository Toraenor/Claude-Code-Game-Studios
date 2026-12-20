using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Stories 019 and 037 played with a simulated keyboard: main menu, slot picker, city select, lobby, a short run, the end
/// screen and Next shift; the stars land in the picked slot; the slot picker's cards and delete; the city select's locks,
/// stars and Back. The saves are kept in memory (never the player's files); every slot has seen How to Play. The first
/// shift's delivery values are shortened for the run and put back after the test.
/// </summary>
public class TourFlowTests : RunFixture
{
    private DeliveryTuning _tuning;
    private string _tuningBefore;

    public override void Setup()
    {
        base.Setup();
        for (int n = 1; n <= 3; n++) Slots.File(n).Text = new TourProgress { SeenHowTo = true }.ToJson();
    }

    // A slot's file holding these results (and How to Play seen)
    private void Fill(int slot, params (string id, int stars)[] results)
    {
        TourProgress p = new TourProgress { SeenHowTo = true };
        foreach ((string id, int stars) in results) p.Record(id, stars, stars + 2);
        Slots.File(slot).Text = p.ToJson();
    }

    public override void TearDown()
    {
        if (_tuning != null) JsonUtility.FromJsonOverwrite(_tuningBefore, _tuning);
        _tuning = null;
        SeatMemory.Clear();
        base.TearDown();
    }

    private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition(), "timed out waiting for " + what);
    }

    private static string Scene => SceneManager.GetActiveScene().name;

    private IEnumerator Menu()
    {
        SceneManager.LoadScene("MainMenu");
        for (int i = 0; i < 12; i++) yield return null;
    }

    private static CitySelectScreen Cities => Object.FindFirstObjectByType<CitySelectScreen>();

    private static SlotPickerScreen Picker => Object.FindFirstObjectByType<SlotPickerScreen>();

    private static ShiftLoader Loader => Object.FindFirstObjectByType<ShiftLoader>();

    // In the game scene: finds the run's parts, and makes the shift short with one easy star
    private IEnumerator InGame(bool shorten)
    {
        yield return Until(() => Scene == "Game" && Loader != null && Loader.Shift != null, 10f, "the Game scene");
        for (int i = 0; i < 6; i++) yield return null;
        Kitchen = Object.FindFirstObjectByType<Kitchen>();
        Truck = Object.FindFirstObjectByType<TruckController>();
        Run = Object.FindFirstObjectByType<DeliveryRun>();
        if (!shorten) yield break;
        _tuning = Run.Tuning;
        _tuningBefore = JsonUtility.ToJson(_tuning);
        _tuning.shiftSeconds = 5f;
        _tuning.starPoints = new[] { 10, 100000, 200000 };
        _tuning.rivalsOn = false;
        _tuning.coldLoss = 0f;
    }

    private IEnumerator JoinBoth()
    {
        foreach (var key in new[] { Kb.spaceKey, Kb.spaceKey, Kb.enterKey }) yield return Tap(key);
        yield return Until(() => !Truck.ControlLocked, 10f, "the run to start");
    }

    // Menu -> slot picker -> city select -> first shift -> lobby -> run -> one delivery -> the end screen.
    // rights = how many cards to the right of slot 1 the picked slot is.
    private IEnumerator PlayFirstShiftToTheEnd(int rights = 0)
    {
        yield return Menu();
        yield return Tap(Kb.enterKey);   // PLAY
        Assert.IsTrue(Picker.IsOpen, "Play opens the slot picker");
        for (int i = 0; i < rights; i++) yield return Tap(Kb.rightArrowKey);
        yield return Tap(Kb.enterKey);   // the slot's PLAY
        Assert.IsTrue(Cities.IsOpen, "a slot opens the city select");
        Assert.AreEqual("MainMenu", Scene);
        yield return Tap(Kb.enterKey);   // the focused shift: the first, on a fresh save
        yield return InGame(true);
        yield return JoinBoth();
        yield return Deliver(0);
        yield return Until(() => Run.State != RunState.Running, 10f, "the shift to end");
        for (int i = 0; i < 6; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator Menu_CitySelect_Lobby_Run_End_NextShift()
    {
        yield return PlayFirstShiftToTheEnd();
        TourDefinition tour = Loader.Tour;
        ShiftDefinition first = tour.FirstShift, second = tour.NextAfter(first);
        Assert.AreSame(first, Loader.Shift, "a fresh save plays the first shift");

        // Saved as soon as the shift ended
        Assert.AreEqual(1, SavedProgress.Current.StarsOf(first.id));
        Assert.AreEqual(1, SavedProgress.Current.DeliveriesOf(first.id));
        StringAssert.Contains(first.id, Slots.File(1).Text, "written to slot 1's file");

        string[] texts = Texts<EndScreen>();
        Assert.That(texts, Has.Member("NEW BEST!"));
        Assert.That(texts, Has.Member("NEW SHIFT OPEN: " + second.displayName));
        Assert.That(texts, Has.Member("NEXT SHIFT"));
        Assert.That(texts, Has.Member("CITIES"));
        Assert.That(texts, Has.Member("CHANGE SEATS"));

        // Next shift is the default choice: Enter after the input guard plays it, with the same seats
        yield return new WaitForSecondsRealtime(1f);
        yield return Tap(Kb.enterKey);
        yield return Until(() => Loader != null && Loader.Shift == second, 10f, "the next shift to load");
        yield return InGame(false);
        Assert.AreSame(second.delivery, Run.Tuning, "the run plays the next shift's values");
        yield return Until(() => !Truck.ControlLocked, 10f, "the countdown with the same seats");
    }

    [UnityTest]
    public IEnumerator EndScreen_Retry_ReplaysTheSameShift_AndCitiesReturnsToTheCitySelect()
    {
        yield return PlayFirstShiftToTheEnd();
        ShiftDefinition first = Loader.Shift;
        yield return new WaitForSecondsRealtime(1f);
        yield return Tap(Kb.rightArrowKey);   // NEXT SHIFT -> RETRY
        yield return Tap(Kb.enterKey);
        yield return InGame(false);
        Assert.AreSame(first, Loader.Shift, "Retry plays the same shift");
        yield return Until(() => !Truck.ControlLocked, 10f, "the countdown with the same seats");

        // The second result is not a new best
        yield return Deliver(0);
        yield return Until(() => Run.State != RunState.Running, 10f, "the shift to end");
        for (int i = 0; i < 6; i++) yield return null;
        Assert.That(Texts<EndScreen>(), Has.No.Member("NEW BEST!"));
        Assert.That(Texts<EndScreen>().Where(t => t.StartsWith("NEW SHIFT OPEN")), Is.Empty, "nothing new opened");

        yield return new WaitForSecondsRealtime(1f);
        foreach (var key in new[] { Kb.leftArrowKey }) yield return Tap(key);   // wraps from NEXT SHIFT to CITIES
        yield return Tap(Kb.enterKey);
        yield return Until(() => Scene == "MainMenu" && Cities != null && Cities.IsOpen, 10f, "the city select");
    }

    [UnityTest]
    public IEnumerator CitySelect_ShowsStarsAndLocks_AndBackReturnsToTheMainMenu()
    {
        yield return Menu();
        TourDefinition tour = Cities.Tour;
        CityDefinition city = tour.cities[0];
        Fill(1, (city.shifts[0].id, 2));
        yield return Tap(Kb.enterKey);   // PLAY
        yield return Tap(Kb.enterKey);   // slot 1
        Assert.IsTrue(Cities.IsOpen);

        UiNav nav = Cities.Nav;
        Assert.IsTrue(nav.Items[0].Enabled, "shift 1 open");
        Assert.IsTrue(nav.Items[1].Enabled, "shift 2 opened by shift 1's star");
        Assert.IsFalse(nav.Items[2].Enabled, "shift 3 locked");
        Assert.AreEqual(1, nav.Index, "the focus is on the shift to play next");
        string[] texts = Texts<CitySelectScreen>();
        Assert.That(texts, Has.Member("Get 1 star in " + city.shifts[1].displayName + " to open"), "what opens it, in words");
        Assert.That(texts, Has.Member(city.displayName.ToUpperInvariant()));
        Assert.That(texts, Has.Member("Pizza of the city: " + city.pizzaName));
        Assert.That(texts, Has.Member("2 / " + tour.StarsAvailable + " stars"));

        yield return Tap(Kb.downArrowKey);   // skips the locked shift, wraps to shift 1
        Assert.AreEqual(0, nav.Index);
        yield return Tap(Kb.escapeKey);
        Assert.IsFalse(Cities.IsOpen, "Back closes the city select");
        Assert.IsTrue(Picker.IsOpen, "one step back: the slot picker");
        yield return Tap(Kb.escapeKey);
        Assert.IsFalse(Picker.IsOpen, "Back closes the slot picker");
        Assert.AreEqual("MainMenu", Scene);
        Assert.That(Texts<MainMenuScreen>(), Has.Member("PLAY"), "the main menu shows again");
    }

    [UnityTest]
    public IEnumerator PickedSlot_GetsTheStars_AndTheOthersStayEmpty()
    {
        yield return PlayFirstShiftToTheEnd(1);   // slot 2
        ShiftDefinition first = Loader.Tour.FirstShift;
        Assert.AreEqual(2, SavedProgress.Slot);
        Assert.AreEqual(2, GameSettings.LastSlot, "remembered on this PC");
        StringAssert.Contains(first.id, Slots.File(2).Text, "the stars land in slot 2");
        StringAssert.DoesNotContain(first.id, Slots.File(1).Text);
        StringAssert.DoesNotContain(first.id, Slots.File(3).Text);

        // CITIES stays in the picked slot
        yield return new WaitForSecondsRealtime(1f);
        yield return Tap(Kb.leftArrowKey);   // CITIES
        yield return Tap(Kb.enterKey);
        yield return Until(() => Scene == "MainMenu" && Cities != null && Cities.IsOpen, 10f, "the city select");
        Assert.AreEqual(2, SavedProgress.Slot);
        Assert.AreEqual(1, SavedProgress.Current.StarsOf(first.id));
    }

    [UnityTest]
    public IEnumerator SlotPicker_ShowsTheSlots_FocusesTheLastOne_AndDeletesOnlyOneAfterAsking()
    {
        // Up/down go straight to the active menu: in the full play-mode suite a simulated arrow key here trips the Input
        // System's own read-value cache check ("Cached unprocessed value unexpectedly became outdated"); alone it passes.
        // Arrow keys on menus are covered by CitySelect_ShowsStarsAndLocks; Enter and Esc stay real key presses.
        void Down() => Picker.GetComponent<MenuInput>().Nav.Move(1);
        GameSettings.LastSlot = 2;
        yield return Menu();
        TourDefinition tour = Cities.Tour;
        CityDefinition city = tour.cities[0];
        Fill(1, (city.shifts[0].id, 1));
        Fill(2, (city.shifts[0].id, 3), (city.shifts[1].id, 1));
        yield return Tap(Kb.enterKey);   // PLAY
        Assert.IsTrue(Picker.IsOpen);
        Assert.AreEqual(3, Picker.SlotCount);
        string[] texts = Texts<SlotPickerScreen>();
        Assert.That(texts, Has.Member("SLOT 1"));
        Assert.That(texts, Has.Member("SLOT 3"));
        Assert.That(texts, Has.Member("4 / " + tour.StarsAvailable + " stars"), "slot 2's stars out of the tour's");
        Assert.That(texts, Has.Member(city.displayName + " - Shift 3: " + city.shifts[2].displayName), "slot 2's furthest open shift");
        Assert.That(texts, Has.Member("Empty \u2014 new game"), "slot 3");
        UiNav nav = Picker.Nav;
        Assert.AreEqual("PLAY", nav.Focused.Text);
        Assert.AreEqual(1, nav.Focused.Column, "the last slot used is focused");

        Down();   // DELETE of slot 2
        Assert.AreEqual("DELETE", nav.Focused.Text);
        yield return Tap(Kb.enterKey);
        Assert.IsTrue(Picker.Confirming, "delete asks first");
        yield return Tap(Kb.enterKey);       // CANCEL is the default
        Assert.IsFalse(Picker.Confirming);
        StringAssert.Contains(city.shifts[1].id, Slots.File(2).Text, "cancel keeps the slot");

        Down();
        yield return Tap(Kb.enterKey);
        Assert.IsTrue(Picker.Confirming);
        Down();   // DELETE
        yield return Tap(Kb.enterKey);
        Assert.IsFalse(Picker.Confirming);
        Assert.IsNull(Slots.File(2).Text, "slot 2's file is removed");
        StringAssert.Contains(city.shifts[0].id, Slots.File(1).Text, "slot 1 is untouched");
        Assert.IsNotNull(Slots.File(3).Text, "slot 3 is untouched");
        Assert.That(Texts<SlotPickerScreen>().Count(t => t == "Empty \u2014 new game"), Is.EqualTo(2));
        Assert.AreEqual(1, Picker.Nav.Focused.Column, "the focus stays on the slot");

        yield return Tap(Kb.escapeKey);
        Assert.IsFalse(Picker.IsOpen);
        Assert.That(Texts<MainMenuScreen>(), Has.Member("PLAY"), "Back returns to the main menu");
    }

    // Needs a game view: run without -batchmode. Writes to the folder in SLOT_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator SlotScreenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("SLOT_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no SLOT_SHOTS folder");
        System.IO.Directory.CreateDirectory(folder);
        for (int n = 1; n <= 3; n++) Slots.File(n).Text = null;

        yield return Menu();
        yield return Tap(Kb.enterKey);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "01-slot-picker-all-empty");

        CityDefinition city = Cities.Tour.cities[0];
        Fill(1, (city.shifts[0].id, 3), (city.shifts[1].id, 2));
        yield return Tap(Kb.escapeKey);
        yield return Tap(Kb.enterKey);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "02-slot-picker-one-slot-with-stars");

        yield return Tap(Kb.downArrowKey);   // DELETE of slot 1
        yield return Tap(Kb.enterKey);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "03-delete-confirmation");
    }

    // Needs a game view: run without -batchmode. Writes to the folder in CITY_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("CITY_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no CITY_SHOTS folder");
        System.IO.Directory.CreateDirectory(folder);

        yield return Menu();
        yield return Tap(Kb.enterKey);
        yield return Tap(Kb.enterKey);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "01-city-select-fresh-save");

        yield return Tap(Kb.enterKey);
        yield return InGame(true);
        yield return JoinBoth();
        yield return Deliver(0);
        yield return Until(() => Run.State != RunState.Running, 10f, "the shift to end");
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot(folder, "02-end-screen-new-best-and-shift-opened");

        yield return Tap(Kb.leftArrowKey);   // CITIES
        yield return Tap(Kb.enterKey);
        yield return Until(() => Scene == "MainMenu" && Cities != null && Cities.IsOpen, 10f, "the city select");
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "03-city-select-newly-opened-shift");

        CityDefinition city = Cities.Tour.cities[0];
        SavedProgress.Current.Record(city.shifts[0].id, 3, 9);
        SavedProgress.Current.Record(city.shifts[1].id, 2, 7);
        SavedProgress.Save();
        yield return Tap(Kb.escapeKey);   // the slot picker
        yield return Tap(Kb.enterKey);    // the same slot again, read from its file
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "04-city-select-with-stars");
    }
}
