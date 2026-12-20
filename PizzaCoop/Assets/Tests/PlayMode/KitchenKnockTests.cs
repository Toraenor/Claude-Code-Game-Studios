using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

/// <summary>
/// Story 033 and the user's rule of 2026-12-15: steering never makes anything fall; an obstacle or a crash knocks 25 to
/// 50 % of everything loose; ingredients leave by the back window, pizzas and boxes stay in the kitchen.
/// Drives the real truck in the Game scene with a simulated keyboard.
/// </summary>
public class KitchenKnockTests : RunFixture
{
    private const float CounterTop = 0.85f;

    // Story 020: the oven is a machine of the kitchen
    private OvenSlot Oven => Kitchen.Machines.OfType<OvenMachine>().Single().Slot;

    // Story 020: ingredients are assets; these come from the kitchen's own bins
    private static IngredientDefinition Ingredient(string id) =>
        Object.FindObjectsByType<KitchenStation>(FindObjectsSortMode.None).First(s => s.Kind == StationKind.Bin && s.Ingredient.id == id).Ingredient;

    private LooseItem OnCounter(KitchenItem item, float z)
    {
        LooseItem lying = new LooseItem(item, new Vector3(0.78f, CounterTop, z), Vector3.zero);
        Kitchen.AddLoose(lying);
        return lying;
    }

    // One of each on the counter, a pizza in the oven
    private LooseItem[] Fill()
    {
        Oven.Put(KitchenItem.NewBase());
        return new[]
        {
            OnCounter(KitchenItem.NewBase(), -0.3f),
            OnCounter(KitchenItem.FromBin(Ingredient("cheese")), -0.7f),
            OnCounter(KitchenItem.NewBox(0, new[] { Ingredient("cheese") }), -1f),
        };
    }

    [UnityTest]
    public IEnumerator TurningDriftingAndBraking_KnockNothingLoose()
    {
        var left = Kb.leftArrowKey;
        var right = Kb.rightArrowKey;
        int clean = 0;
        foreach (string move in new[] { "turn", "handbrake", "brake" })
            foreach (var side in new[] { right, left })
                foreach (float speed in new[] { 10f, 18f, 26f })
                {
                    yield return StartRun();
                    InputAction action = move == "turn" ? null : Resources.FindObjectsOfTypeAll<InputActionReference>()
                        .First(r => r.action != null && r.action.actionMap.name == "Driver" && r.action.name.ToLower() == move).action;
                    var key = action?.controls.OfType<UnityEngine.InputSystem.Controls.KeyControl>().First(k => k.device == Kb);
                    for (int i = 0; i < 10; i++) { Truck.SetLocalVelocity(speed, 0f); yield return new WaitForFixedUpdate(); }
                    LooseItem[] things = Fill();
                    int knocked = 0;
                    Kitchen.Physics.KnockedLoose += (count, all) => knocked += count;
                    float most = 0f;
                    Press(side);
                    if (key != null) Press(key);
                    for (int i = 0; i < 60 && Crashes == 0; i++)
                    {
                        // A drift slows the truck on its own; a plain turn is held at speed
                        if (move == "turn") Truck.SetLocalVelocity(speed, Truck.LateralSpeed);
                        yield return new WaitForFixedUpdate();
                        most = Mathf.Max(most, Kitchen.Physics.Felt);
                    }
                    if (key != null) Release(key);
                    Release(side);
                    for (int i = 0; i < 20 && Crashes == 0; i++) yield return new WaitForFixedUpdate();
                    Debug.Log($"STEER {move} {(side == right ? "right" : "left")} {speed * 3.6f:0} km/h: push {most:0}, crashes {Crashes}, knocked {knocked}");
                    if (Crashes > 0) continue;
                    clean++;
                    Assert.AreEqual(0, knocked);
                    Assert.IsFalse(Oven.IsEmpty, "the oven keeps its pizza");
                    foreach (LooseItem thing in things)
                    {
                        Assert.IsTrue(Kitchen.Loose.Contains(thing), thing.Item.Kind + " is still there");
                        Assert.Greater(thing.Position.y, CounterTop - 0.05f, thing.Item.Kind + " is still on the counter");
                    }
                }
        Assert.GreaterOrEqual(clean, 9, "enough of the moves ended without a crash to mean something");
    }

    [UnityTest]
    public IEnumerator HowMany_IsAlwaysAQuarterToAHalf()
    {
        yield return StartRun();
        KitchenPhysics physics = Kitchen.Physics;
        for (int things = 2; things <= 30; things++)
            foreach (float severity in new[] { 0f, 0.3f, 0.7f, 1f })
                Assert.That(physics.HowMany(things, severity, 0f) / (float)things, Is.InRange(0.25f, 0.5f), things + " things");
        Assert.AreEqual(0, physics.HowMany(0, 1f, 0f));
        Assert.AreEqual(1, physics.HowMany(1, 1f, 0.49f), "a single thing goes by chance");
        Assert.AreEqual(0, physics.HowMany(1, 1f, 0.51f));
    }

    [UnityTest]
    public IEnumerator DrivingIntoAWall_KnocksAShareLoose_Once()
    {
        yield return StartRun();
        Fill();
        List<int> counts = new List<int>();
        int things = 0;
        Kitchen.Physics.KnockedLoose += (count, all) => { counts.Add(count); things = all; };
        // Off to the right until something solid stops the truck
        Truck.Heading += Mathf.PI / 2f;
        for (int i = 0; i < 500 && Crashes == 0; i++)
        {
            Truck.SetLocalVelocity(16f, 0f);
            yield return new WaitForFixedUpdate();
        }
        Assert.Greater(Crashes, 0, "it hit something");
        for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, counts.Count, "one crash counts once");
        Assert.That(counts[0] / (float)things, Is.InRange(0.25f, 0.5f));
    }

    [UnityTest]
    public IEnumerator Ingredients_LeaveThroughTheWindow_PizzasAndBoxesStay()
    {
        yield return StartRun();
        KitchenPhysics physics = Kitchen.Physics;
        KitchenPhysicsTuning t = physics.Tuning;
        KitchenItem box = KitchenItem.NewBox(0, new[] { Ingredient("cheese") });
        for (int i = 0; i < 4; i++) OnCounter(KitchenItem.FromBin(Ingredient("cheese")), -0.2f - i * 0.28f);
        OnCounter(box, -0.6f);
        int ingredientsLost = 0;
        // Hit after hit, until the kitchen is empty
        for (int hit = 0; hit < 40 && Kitchen.Loose.Any(l => l.Position.y > 0.5f); hit++)
        {
            physics.Knock(1f, Vector3.zero);
            foreach (LostFood.Piece piece in physics.Lost.Pieces) Assert.AreEqual(ItemKind.Ingredient, piece.Item.Kind);
            ingredientsLost = 4 - Kitchen.Loose.Count(l => l.Item.Kind == ItemKind.Ingredient);
            Vector3[] was = physics.Lost.Pieces.Select(p => p.Position).ToArray();
            for (int i = 0; i < 60 && physics.Lost.Pieces.Any(p => !p.Outside); i++)
            {
                Truck.SetLocalVelocity(20f, 0f);
                yield return null;
                foreach (LostFood.Piece piece in physics.Lost.Pieces.Where(p => p.Outside && p.Scale == 1f))
                {
                    Assert.That(Mathf.Abs(piece.Position.x - t.windowCentre.x), Is.LessThan(t.windowHalfSize.x), "through the opening");
                    Assert.That(Mathf.Abs(piece.Position.y - t.windowCentre.y), Is.LessThan(t.windowHalfSize.y), "through the opening");
                }
            }
        }
        Assert.AreEqual(4, ingredientsLost);
        yield return new WaitForSeconds(1.5f);
        LooseItem lying = Kitchen.Loose.Single();
        Assert.AreSame(box, lying.Item, "the box is still in the truck");
        Assert.AreEqual(0f, lying.Position.y, 0.02f, "on the floor, to be picked up");
        yield return new WaitForSeconds(t.roadSeconds);
        Assert.AreEqual(0, physics.Lost.Pieces.Count, "nothing is left on the road");
    }

    // One piece tumbling on the road, one still on its way to the window
    private IEnumerator LoseTwo()
    {
        KitchenPhysics physics = Kitchen.Physics;
        Vector3 from = new Vector3(0.7f, CounterTop, -0.6f);
        physics.Lose(KitchenItem.FromBin(Ingredient("cheese")), from);
        yield return new WaitForSeconds(physics.Tuning.exitSeconds + 0.3f);
        physics.Lose(KitchenItem.FromBin(Ingredient("sauce")), from);
        yield return null;
        yield return null;
        Assert.IsTrue(physics.Lost.Pieces[0].Outside);
        Assert.IsFalse(physics.Lost.Pieces[1].Outside);
    }

    [UnityTest]
    public IEnumerator Pause_FreezesLostFood_AndResumeLetsItFinish()
    {
        yield return StartRun();
        yield return LoseTwo();
        yield return Tap(Kb.escapeKey);
        Assert.AreEqual(0f, Time.timeScale, "paused");
        LostFood lost = Kitchen.Physics.Lost;
        // The truck is still easing to its last pose on the frame of the pause: compare from here
        Vector3[] was = lost.Pieces.Select(p => p.Position).ToArray();
        yield return new WaitForSecondsRealtime(1f);
        Assert.AreEqual(2, lost.Pieces.Count);
        for (int i = 0; i < 2; i++) Assert.Less(Vector3.Distance(was[i], lost.Pieces[i].Position), 0.001f, "frozen");
        yield return Tap(Kb.escapeKey);
        Assert.AreEqual(1f, Time.timeScale, "resumed");
        yield return new WaitForSeconds(Kitchen.Physics.Tuning.exitSeconds + Kitchen.Physics.Tuning.roadSeconds + 0.2f);
        Assert.AreEqual(0, lost.Pieces.Count, "both finished and went away");
    }

    [UnityTest]
    public IEnumerator Restart_WithFoodInTheAir_StartsClean()
    {
        yield return StartRun();
        yield return LoseTwo();
        Kitchen before = Kitchen;
        yield return Tap(Kb.escapeKey);
        yield return Tap(Kb.downArrowKey);   // RESTART
        yield return Tap(Kb.enterKey);
        yield return Tap(Kb.downArrowKey);   // from CANCEL to RESTART
        yield return Tap(Kb.enterKey);
        float until = Time.realtimeSinceStartup + 10f;
        while (before != null && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsTrue(before == null, "the scene was loaded again");
        for (int i = 0; i < 12; i++) yield return null;
        Kitchen after = Object.FindFirstObjectByType<Kitchen>();
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(0, after.Physics.Lost.Pieces.Count);
        Assert.AreEqual(0, Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => t.name.StartsWith("KitchenIngredient")), "no food left over");
    }

    [UnityTest]
    public IEnumerator EndOfTheRun_LostFoodStillFinishes()
    {
        yield return StartShift(2f, 1, 2, 3);
        float until = Time.realtimeSinceStartup + 10f;
        while (!Truck.ControlLocked && Time.realtimeSinceStartup < until) yield return null;   // the time runs out
        Assert.IsTrue(Truck.ControlLocked, "the run ended");
        yield return LoseTwo();
        yield return new WaitForSeconds(Kitchen.Physics.Tuning.exitSeconds + Kitchen.Physics.Tuning.roadSeconds + 0.2f);
        Assert.AreEqual(0, Kitchen.Physics.Lost.Pieces.Count, "nothing hangs in the air behind the end screen");
    }

    // The tuning's window must be the hole the truck model really has: what its four rear wall boxes leave free
    [UnityTest]
    public IEnumerator TheWindowInTheTuning_IsTheHoleInTheTruck()
    {
        yield return StartRun();
        Bounds lower = Part("KitchenBox_RearLower"), upper = Part("KitchenBox_RearUpper"), a = Part("KitchenBox_RearPillarL"), b = Part("KitchenBox_RearPillarR");
        if (a.center.x > b.center.x) (a, b) = (b, a);
        KitchenPhysicsTuning t = Kitchen.Physics.Tuning;
        Assert.GreaterOrEqual(t.windowCentre.x - t.windowHalfSize.x, a.max.x - 0.02f);
        Assert.LessOrEqual(t.windowCentre.x + t.windowHalfSize.x, b.min.x + 0.02f);
        Assert.GreaterOrEqual(t.windowCentre.y - t.windowHalfSize.y, lower.max.y - 0.02f);
        Assert.LessOrEqual(t.windowCentre.y + t.windowHalfSize.y, upper.min.y + 0.02f);
        Assert.That(t.windowCentre.z, Is.InRange(lower.min.z - 0.02f, lower.max.z + 0.02f));
    }

    private Bounds Part(string partName)
    {
        MeshFilter f = Truck.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == partName);
        Bounds mesh = f.sharedMesh.bounds, box = default;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
            Vector3 p = Kitchen.transform.InverseTransformPoint(f.transform.TransformPoint(corner));
            if (i == 0) box = new Bounds(p, Vector3.zero); else box.Encapsulate(p);
        }
        return box;
    }
}
