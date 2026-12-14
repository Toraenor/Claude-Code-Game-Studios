using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The alpha flow played with a simulated keyboard (design/ux/alpha-player-flow.md AC2, AC3, AC6, AC8): main menu to the
/// game scene (How to Play first time), both seats joined on one keyboard, the countdown, pause and resume.
/// </summary>
public class FlowTests : InputTestFixture
{
    private Keyboard _kb;

    public override void Setup()
    {
        base.Setup();
        _kb = InputSystem.AddDevice<Keyboard>();
        PlayerPrefs.DeleteKey("pr.seenHowTo");
        Time.timeScale = 1f;
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PlayerPrefs.DeleteKey("pr.seenHowTo");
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
        Assert.IsFalse(GameSettings.SeenHowTo);

        yield return Tap(_kb.enterKey);            // PLAY (focused by default) -> How to Play, first run
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "How to Play opens before the lobby");
        yield return Tap(_kb.enterKey);            // NEXT -> card 2
        yield return Tap(_kb.enterKey);            // NEXT -> card 3
        yield return Tap(_kb.enterKey);            // DONE -> game
        yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Game", 10f, "the Game scene");
        Assert.IsTrue(GameSettings.SeenHowTo, "How to Play is shown once");
    }

    [UnityTest]
    public IEnumerator MainMenu_SecondPlayGoesStraightToTheGame()
    {
        GameSettings.SeenHowTo = true;
        yield return LoadScene("MainMenu");
        yield return Tap(_kb.enterKey);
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
