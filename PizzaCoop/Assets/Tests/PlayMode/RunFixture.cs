using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

/// <summary>Base of the tests that play a real run of the Game scene with a simulated keyboard.</summary>
public abstract class RunFixture : InputTestFixture
{
    protected Keyboard Kb;
    protected Kitchen Kitchen;
    protected TruckController Truck;
    protected DeliveryRun Run;
    /// <summary>Crashes since the run started.</summary>
    protected int Crashes;

    private DeliveryTuning _tuning;
    private string _tuningBefore;

    public override void Setup()
    {
        base.Setup();
        Kb = InputSystem.AddDevice<Keyboard>();
        // The fixture restarts the input step counter, but the actions remember the step of their last press: without this,
        // a press of an earlier test comes back as "pressed this frame" when the counter reaches that number again
        foreach (InputActionAsset asset in Resources.FindObjectsOfTypeAll<InputActionAsset>())
            foreach (InputActionMap map in asset.actionMaps)
                foreach (InputAction action in map.actions) action.Reset();
        Time.timeScale = 1f;
    }

    public override void TearDown()
    {
        if (_tuning != null) JsonUtility.FromJsonOverwrite(_tuningBefore, _tuning);   // the asset outlives the scene
        _tuning = null;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        base.TearDown();
    }

    /// <summary>Loads the game, joins both seats and waits for the countdown to end.</summary>
    protected IEnumerator StartRun()
    {
        yield return LoadGame();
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
    protected IEnumerator StartShift(float seconds, float patience, int[] starPoints)
    {
        yield return LoadGame();
        _tuning = Run.Tuning;
        _tuningBefore = JsonUtility.ToJson(_tuning);
        _tuning.shiftSeconds = seconds;
        if (patience > 0f) _tuning.patienceSeconds = patience;
        _tuning.starPoints = starPoints;
        yield return StartRun();
    }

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
}
