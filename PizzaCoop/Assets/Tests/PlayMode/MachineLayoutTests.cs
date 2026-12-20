using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Story 020 in the test layout (MachineTest scene: Naples with the cutting board in place of the pepperoni bin, and a
/// recipe of sliced mushrooms): slice, top, bake and box a pizza with a prepared ingredient. The cook's actions are the
/// kitchen's own (<see cref="Kitchen.Plan"/>), asked for at a spot in reach of each station. Also the screenshots of the story.
/// A RunFixture for its input reset: the cook's actions must not keep an earlier test's simulated keyboard.
/// </summary>
public class MachineLayoutTests : RunFixture
{
    // How far from a station's footprint the cook stands to use it (m), inside the kitchen's reach
    private const float Standoff = 0.2f;
    private const string ScenePath = "Assets/Scenes/MachineTest.unity";

    private Kitchen _kitchen;
    private CuttingBoard _board;

    [UnitySetUp]
    public IEnumerator LoadTestScene()
    {
        // A Game scene left by an earlier fixture still holds the seats' maps to that fixture's keyboard, which is gone.
        // A new Game scene's GameRun frees them before the old one unloads; this scene has no GameRun, so the test does it.
        // The maps of an asset share one state, so the whole asset is off while the devices change: an enabled map would
        // try to keep its old, gone controls
        foreach (InputActionAsset asset in Resources.FindObjectsOfTypeAll<InputActionAsset>())
        {
            if (!asset.actionMaps.Any(m => m.devices.HasValue)) continue;
            InputActionMap[] on = asset.actionMaps.Where(m => m.enabled).ToArray();
            foreach (InputActionMap map in on) map.Disable();
            foreach (InputActionMap map in asset.actionMaps)
                if (map.devices.HasValue) map.devices = new InputDevice[0];
            foreach (InputActionMap map in on) map.Enable();
        }
#if UNITY_EDITOR
        // By path: the test scene is not in the build
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        Assert.Ignore("the machine test scene is loaded from the editor's assets");
#endif
        yield return null;
        yield return null;
        _kitchen = Object.FindFirstObjectByType<Kitchen>();
        _board = Object.FindFirstObjectByType<CuttingBoard>();
        Assert.IsTrue(_kitchen != null && _kitchen.enabled, "the kitchen started with the test layout");
        Assert.IsNotNull(_board, "the test layout has a cutting board");
    }

    private KitchenStation Station(string name) => _kitchen.Stations.Single(s => s.name == name);

    // A spot in front of a station, on the aisle side
    private Vector2 At(KitchenStation station)
    {
        Rect r = station.Footprint;
        return new Vector2(r.center.x < _kitchen.Floor.center.x ? r.xMax + Standoff : r.xMin - Standoff, r.center.y);
    }

    private void Do(KitchenStation station, string label)
    {
        KitchenAction? action = _kitchen.Plan(At(station));
        Assert.AreEqual(label, action?.Label);
        Assert.IsNotNull(action.Value.Run, label + " does something");
        action.Value.Run();
    }

    // The bins stand close together, so the cook's hand is filled as their bin would
    private void TakeFromBin(string bin) => ((IKitchenHost)_kitchen).PutInHands(KitchenItem.FromBin(Station(bin).Ingredient));

    [UnityTest]
    public IEnumerator SliceTopBakeBox_APizzaWithSlicedMushrooms_FillsItsOrder()
    {
        KitchenStation counter = Station("Counter");
        TakeFromBin("BinDough");
        Do(counter, "Roll out the dough");
        yield return new WaitForSeconds(0.2f);
        TakeFromBin("BinSauce");
        Do(counter, "Add Sauce");
        TakeFromBin("BinCheese");
        Do(counter, "Add Cheese");

        TakeFromBin("BinMushrooms");
        Do(_board.Station, "Put it on the board");
        for (int i = 0; i < _board.Tuning.presses; i++) Do(_board.Station, "Slice");
        Do(_board.Station, "Take Sliced mushrooms");
        Do(counter, "Add Sliced mushrooms");

        Do(counter, "Pick up Pizza");
        KitchenStation oven = Station("Oven");
        Do(oven, "Bake it");
        OvenMachine ovenMachine = oven.GetComponent<OvenMachine>();
        yield return new WaitForSeconds(0.1f);
        ovenMachine.Slot.Pizza.CookSeconds = _kitchen.Tuning.bakeTime;
        Do(oven, "Take pizza off the oven");
        Do(Station("Rack"), "Box it");

        Assert.AreEqual(1, _kitchen.BoxesInRack);
        Order boxed = _kitchen.Orders.Orders.Single(o => o.Status == OrderStatus.Boxed);
        Assert.AreEqual("Funghi Tagliati", boxed.Recipe.name);
    }

    // Needs a game view: run without -batchmode. Writes to the folder in MACHINE_SHOTS, else skipped.
    [UnityTest]
    public IEnumerator Screenshots()
    {
        string folder = System.Environment.GetEnvironmentVariable("MACHINE_SHOTS");
        if (string.IsNullOrEmpty(folder) || Application.isBatchMode) Assert.Ignore("no game view or no MACHINE_SHOTS folder");
        System.IO.Directory.CreateDirectory(folder);

        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(folder, "01-test-layout");

        TakeFromBin("BinMushrooms");
        Do(_board.Station, "Put it on the board");
        while (_board.Progress < 0.5f) Do(_board.Station, "Slice");
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Shot(folder, "02-board-half-way");

        yield return Shot(folder, "03-order-board-tickets");
    }
}
