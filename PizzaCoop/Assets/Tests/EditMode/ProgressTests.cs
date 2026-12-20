using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Story 019: the saved progress (best result rule, save and load, missing and damaged file, unknown ids) and the
/// unlocking rules, on a small tour made in memory. File tests use a temporary folder, removed after each test.
/// </summary>
public class ProgressTests
{
    private string _folder;
    private TourDefinition _tour;
    private CityDefinition _first, _second;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "PizzaRushProgressTests", System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _first = City("first", 0, "a-1", "a-2", "a-3");
        _second = City("second", 3, "b-1", "b-2");
        _tour = ScriptableObject.CreateInstance<TourDefinition>();
        _tour.cities = new[] { _first, _second };
        _tour.starsToOpenNextShift = 1;
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        foreach (CityDefinition city in _tour.cities)
        {
            foreach (ShiftDefinition shift in city.shifts) Object.DestroyImmediate(shift);
            Object.DestroyImmediate(city);
        }
        Object.DestroyImmediate(_tour);
    }

    private static CityDefinition City(string id, int starsToOpen, params string[] shiftIds)
    {
        CityDefinition city = ScriptableObject.CreateInstance<CityDefinition>();
        city.id = id;
        city.starsToOpen = starsToOpen;
        city.shifts = shiftIds.Select(s =>
        {
            ShiftDefinition shift = ScriptableObject.CreateInstance<ShiftDefinition>();
            shift.id = s;
            shift.displayName = s;
            return shift;
        }).ToArray();
        return city;
    }

    // ---- Best result ----

    [Test]
    public void AWorseResult_NeverOverwritesABetterOne()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 2, 7);
        TourProgress.RecordResult r = p.Record("a-1", 1, 5);
        Assert.AreEqual(2, p.StarsOf("a-1"));
        Assert.AreEqual(7, p.DeliveriesOf("a-1"));
        Assert.IsFalse(r.BetterStars);
        Assert.IsFalse(r.MoreDeliveries);
    }

    [Test]
    public void StarsAndDeliveries_KeepTheirBestSeparately()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 3, 4);
        TourProgress.RecordResult r = p.Record("a-1", 1, 9);
        Assert.AreEqual(3, p.StarsOf("a-1"));
        Assert.AreEqual(9, p.DeliveriesOf("a-1"));
        Assert.IsFalse(r.BetterStars);
        Assert.IsTrue(r.MoreDeliveries);
    }

    [Test]
    public void ABetterResult_IsANewBest_AnEqualOneIsNot()
    {
        TourProgress p = new TourProgress();
        Assert.IsTrue(p.Record("a-1", 1, 3).BetterStars, "first star");
        Assert.IsFalse(p.Record("a-1", 1, 3).BetterStars, "the same again");
        Assert.IsTrue(p.Record("a-1", 2, 3).BetterStars, "one more");
    }

    [Test]
    public void AShiftNeverPlayed_HasNothing()
    {
        TourProgress p = new TourProgress();
        Assert.AreEqual(0, p.StarsOf("a-1"));
        Assert.AreEqual(0, p.DeliveriesOf("a-1"));
        Assert.IsFalse(p.Has("a-1"));
    }

    // ---- Save and load ----

    [Test]
    public void SaveAndLoad_GivesTheSameProgress()
    {
        ProgressFile file = new ProgressFile(_folder);
        TourProgress p = new TourProgress();
        p.Record("a-1", 3, 8);
        p.Record("a-2", 1, 4);
        file.Write(p.ToJson());

        TourProgress loaded = SavedProgress.Load(file);
        Assert.AreEqual(3, loaded.StarsOf("a-1"));
        Assert.AreEqual(8, loaded.DeliveriesOf("a-1"));
        Assert.AreEqual(1, loaded.StarsOf("a-2"));
        Assert.AreEqual(4, loaded.DeliveriesOf("a-2"));
    }

    [Test]
    public void TheFile_HasAVersion_AndOnlyIdsStarsAndCounts()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 2, 5);
        string json = p.ToJson();
        StringAssert.Contains("\"version\": " + TourProgress.Version, json);
        StringAssert.Contains("\"id\": \"a-1\"", json);
        CollectionAssert.AreEquivalent(new[] { "version", "shifts", "id", "stars", "deliveries" },
            System.Text.RegularExpressions.Regex.Matches(json, "\"(\\w+)\":").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct());
    }

    [Test]
    public void ASecondSave_ReplacesTheFirst_AndLeavesNoTemporaryFile()
    {
        ProgressFile file = new ProgressFile(_folder);
        TourProgress p = new TourProgress();
        p.Record("a-1", 1, 1);
        file.Write(p.ToJson());
        p.Record("a-1", 3, 6);
        file.Write(p.ToJson());
        Assert.AreEqual(3, SavedProgress.Load(file).StarsOf("a-1"));
        CollectionAssert.AreEquivalent(new[] { ProgressFile.FileName }, Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    [Test]
    public void AMissingFile_StartsFresh()
    {
        ProgressFile file = new ProgressFile(Path.Combine(_folder, "nothing here"));
        TourProgress p = SavedProgress.Load(file);
        Assert.AreEqual(0, p.Ids.Count());
    }

    [Test]
    public void ADamagedFile_IsKeptAside_AndTheGameStartsFresh()
    {
        File.WriteAllText(Path.Combine(_folder, ProgressFile.FileName), "{ \"version\": 1, \"shifts\": [ { \"id\": \"a-1\", \"sta");
        TourProgress p = null;
        Assert.DoesNotThrow(() => p = SavedProgress.Load(new ProgressFile(_folder)));
        Assert.AreEqual(0, p.Ids.Count());
        Assert.IsFalse(File.Exists(Path.Combine(_folder, ProgressFile.FileName)), "the damaged file left its place");
        string[] aside = Directory.GetFiles(_folder, "progress.broken-*.json");
        Assert.AreEqual(1, aside.Length, "it was kept under another name");
        StringAssert.StartsWith("{ \"version\": 1", File.ReadAllText(aside[0]));
    }

    [TestCase("")]
    [TestCase("not json at all")]
    [TestCase("{}")]
    [TestCase("{ \"version\": 0, \"shifts\": [] }")]
    public void AnUnreadableSave_IsSetAside_NeverThrown(string text)
    {
        MemoryProgressFile file = new MemoryProgressFile { Text = text };
        TourProgress p = SavedProgress.Load(file);
        Assert.AreEqual(0, p.Ids.Count());
        Assert.AreEqual(text, file.Aside);
        Assert.IsNull(file.Text);
    }

    [Test]
    public void ASaveWithAVersionAndNoShifts_ReadsAsEmpty()
    {
        MemoryProgressFile file = new MemoryProgressFile { Text = "{ \"version\": 1 }" };
        Assert.AreEqual(0, SavedProgress.Load(file).Ids.Count());
        Assert.IsNull(file.Aside, "a readable save is not set aside");
    }

    [Test]
    public void IdsTheGameNoLongerKnows_AreKept()
    {
        MemoryProgressFile file = new MemoryProgressFile { Text = "{ \"version\": 1, \"shifts\": [ { \"id\": \"old-city-9\", \"stars\": 2, \"deliveries\": 5 } ] }" };
        TourProgress p = SavedProgress.Load(file);
        p.Record("a-1", 1, 1);
        file.Write(p.ToJson());
        TourProgress again = SavedProgress.Load(file);
        Assert.AreEqual(2, again.StarsOf("old-city-9"));
        Assert.AreEqual(1, again.StarsOf("a-1"));
        Assert.AreEqual(1, _tour.StarsHeld(again), "unknown ids do not count towards the tour");
    }

    [Test]
    public void ResetProgress_ForgetsEverything_AndSaves()
    {
        MemoryProgressFile file = new MemoryProgressFile();
        SavedProgress.Use(file);
        try
        {
            SavedProgress.Current.Record("a-1", 3, 4);
            SavedProgress.Save();
            SavedProgress.Reset();
            Assert.AreEqual(0, SavedProgress.Load(file).StarsOf("a-1"));
        }
        finally { SavedProgress.Use(null); }
    }

    // ---- Unlocking ----

    [Test]
    public void OnAFreshSave_OnlyTheFirstShiftIsOpen()
    {
        TourProgress p = new TourProgress();
        Assert.IsTrue(TourRules.ShiftOpen(_tour, p, _first, 0));
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _first, 1));
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _first, 2));
        Assert.IsFalse(TourRules.CityOpen(_tour, p, _second));
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _second, 0));
    }

    [Test]
    public void AShiftOpens_WhenTheOneBeforeHasAStar()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 0, 6);
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _first, 1), "deliveries without a star open nothing");
        p.Record("a-1", 1, 6);
        Assert.IsTrue(TourRules.ShiftOpen(_tour, p, _first, 1));
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _first, 2), "only the next one");
    }

    [Test]
    public void AShiftAfterAnEmptySlot_StaysLocked_AndNothingThrows()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 3, 6);
        ShiftDefinition kept = _first.shifts[0];
        _first.shifts[0] = null;   // a slot left empty in the inspector
        try { Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _first, 1)); }
        finally { _first.shifts[0] = kept; }
    }

    [Test]
    public void ACity_OpensWhenTheTourHoldsItsStars()
    {
        TourProgress p = new TourProgress();
        p.Record("a-1", 2, 1);
        Assert.IsFalse(TourRules.CityOpen(_tour, p, _second), "2 of 3");
        p.Record("a-2", 1, 1);
        Assert.IsTrue(TourRules.CityOpen(_tour, p, _second));
        Assert.IsTrue(TourRules.ShiftOpen(_tour, p, _second, 0), "its first shift with it");
        Assert.IsFalse(TourRules.ShiftOpen(_tour, p, _second, 1));
    }

    [Test]
    public void NewlyOpened_ListsTheNextShift_AndACityOnce()
    {
        TourProgress before = new TourProgress();
        before.Record("a-1", 1, 1);
        before.Record("a-2", 1, 1);
        TourProgress after = before.Clone();
        after.Record("a-2", 2, 1);
        var opened = TourRules.NewlyOpened(_tour, before, after);
        Assert.AreEqual(1, opened.Count);
        Assert.AreSame(_second, opened[0].City);
        Assert.IsNull(opened[0].Shift, "the city, not also its first shift");

        TourProgress fresh = new TourProgress();
        TourProgress one = fresh.Clone();
        one.Record("a-1", 1, 1);
        var next = TourRules.NewlyOpened(_tour, fresh, one);
        Assert.AreEqual(1, next.Count);
        Assert.AreSame(_first.shifts[1], next[0].Shift);
        Assert.AreEqual(0, TourRules.NewlyOpened(_tour, one, one.Clone()).Count, "nothing new, nothing announced");
    }

    [Test]
    public void TheShiftAfterACitysLast_IsTheNextCitysFirst()
    {
        Assert.AreSame(_first.shifts[1], _tour.NextAfter(_first.shifts[0]));
        Assert.AreSame(_second.shifts[0], _tour.NextAfter(_first.shifts[2]));
        Assert.IsNull(_tour.NextAfter(_second.shifts[1]));
    }
}
