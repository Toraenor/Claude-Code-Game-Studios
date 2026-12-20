using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The alpha flow played with a simulated keyboard (design/ux/alpha-player-flow.md AC2, AC3, AC6, AC8): main menu to the
/// game scene through the slot picker (story 037; How to Play the first time in a slot), both seats joined on one keyboard, the countdown, pause and resume.
/// </summary>
public class FlowTests : InputTestFixture
{
    private Keyboard _kb;
    private MemorySaveSlots _slots;
    private int _lastSlotBefore;

    public override void Setup()
    {
        base.Setup();
        _kb = InputSystem.AddDevice<Keyboard>();
        PlayerPrefs.DeleteKey("pr.seenHowTo");
        Time.timeScale = 1f;
        _slots = new MemorySaveSlots();
        SavedProgress.UseFiles(_slots.File);   // stories 019 and 037: the menus read the saves; never the player's
        ShiftChoice.Clear();
        _lastSlotBefore = PlayerPrefs.GetInt("pr.lastSlot", 0);
        PlayerPrefs.DeleteKey("pr.lastSlot");
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PlayerPrefs.DeleteKey("pr.seenHowTo");
        SavedProgress.UseFiles(null);
        ShiftChoice.Clear();
        if (_lastSlotBefore > 0) PlayerPrefs.SetInt("pr.lastSlot", _lastSlotBefore); else PlayerPrefs.DeleteKey("pr.lastSlot");
        PlayerPrefs.Save();
        base.TearDown();
    }

    private IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key, int settleFrames = 4)
    {
        Press(key);
        yield return null;
        yield return null;
        Release(key);
        for (int i = 0; i < settleFrames; i++) yield return null;
    }

    private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string what)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(condition(), "timed out waiting for " + what);
    }

    private static IEnumerator LoadScene(string name)
    {
        SceneManager.LoadScene(name);
        yield return null;
        yield return null;
        for (int i = 0; i < 10; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator MainMenu_PlayShowsHowToPlayFirst_ThenLoadsTheGame()
    {
        yield return LoadScene("MainMenu");
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
        Assert.IsFalse(SavedProgress.Current.SeenHowTo);

        yield return Tap(_kb.enterKey);            // PLAY (focused by default) -> the slot picker (story 037)
        Assert.IsTrue(Object.FindFirstObjectByType<SlotPickerScreen>().IsOpen, "Play opens the slot picker");
        yield return Tap(_kb.enterKey);            // slot 1 (the default) -> How to Play, first time in this slot
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "How to Play opens before the lobby");
        yield return Tap(_kb.enterKey);            // NEXT -> card 2
        yield return Tap(_kb.enterKey);            // NEXT -> card 3
        yield return Tap(_kb.enterKey);            // DONE -> city select (story 019)
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "the city select opens before the lobby");
        Assert.IsTrue(Object.FindFirstObjectByType<CitySelectScreen>().IsOpen);
        yield return Tap(_kb.enterKey);            // the first shift -> game
        yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Game", 10f, "the Game scene");
        Assert.IsTrue(SavedProgress.Current.SeenHowTo, "How to Play is shown once per slot");
        StringAssert.Contains("\"seenHowTo\": true", _slots.File(1).Text, "kept in slot 1's file");
        Assert.IsNull(_slots.File(2).Text, "the other slots are not touched");
    }

    [UnityTest]
    public IEnumerator MainMenu_SecondPlayGoesStraightToTheGame()
    {
        _slots.File(1).Text = new TourProgress { SeenHowTo = true }.ToJson();
        yield return LoadScene("MainMenu");
        yield return Tap(_kb.enterKey);            // PLAY -> slot picker
        yield return Tap(_kb.enterKey);            // slot 1, which saw How to Play -> city select (story 019)
        Assert.IsTrue(Object.FindFirstObjectByType<CitySelectScreen>().IsOpen, "Play opens the city select");
        yield return Tap(_kb.enterKey);            // the first shift
        yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Game", 10f, "the Game scene");
    }

    [UnityTest]
    public IEnumerator Lobby_EscapeReturnsToTheMainMenu()
    {
        yield return LoadScene("Game");
        yield return Tap(_kb.escapeKey);
        yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu", 10f, "the main menu");
    }

    [UnityTest]
    public IEnumerator Run_PauseFreezesTime_AndResumeRestoresIt()
    {
        yield return LoadScene("Game");
        GameRun run = Object.FindFirstObjectByType<GameRun>();
        Assert.IsNotNull(run);
        Assert.IsFalse(run.CanPause, "no pausing in the lobby");

        yield return Tap(_kb.spaceKey, 6);         // the keyboard takes the Cook seat
        yield return Tap(_kb.spaceKey, 6);         // and the Driver seat
        yield return Tap(_kb.enterKey, 6);         // Start
        yield return WaitUntil(() => run.CanPause, 5f, "the countdown to begin");

        yield return Tap(_kb.escapeKey);
        PauseMenu pause = Object.FindFirstObjectByType<PauseMenu>();
        Assert.IsTrue(pause.IsOpen, "Esc opens the pause menu");
        Assert.AreEqual(0f, Time.timeScale, "time is frozen while paused");

        yield return Tap(_kb.escapeKey);           // Cancel = resume
        Assert.IsFalse(pause.IsOpen);
        Assert.AreEqual(1f, Time.timeScale, "resume restores the time scale");
    }
}
