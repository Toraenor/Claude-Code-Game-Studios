using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// Story 037: the save slots. Each slot reads and writes only its own file, delete removes only one, the single save of
/// story 019 becomes slot 1 once, a damaged slot leaves the others readable, "seen the how-to" is per slot. File tests
/// use a temporary folder, removed after each test; never the player's saves.
/// </summary>
public class SaveSlotTests
{
    private string _folder;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "PizzaRushSaveSlotTests", System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        SavedProgress.UseFiles(Slot);
    }

    [TearDown]
    public void TearDown()
    {
        SavedProgress.UseFiles(null);
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private ProgressFile Slot(int n) => new ProgressFile(_folder, ProgressFile.SlotFileName(n));

    private ProgressFile Old => new ProgressFile(_folder, ProgressFile.OldFileName);

    private string[] Files => Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(f => f).ToArray();

    /// <summary>A save another program holds for a while: reading throws while <see cref="Locked"/> is true.</summary>
    private class HeldFile : IProgressFile
    {
        public string Text;
        public bool Locked = true;
        public string Read() => Locked ? throw new IOException("held by another program") : Text;
        public void Write(string text) => Text = text;
        public void SetAside() { }
        public void Delete() => Text = null;
    }

    private static string SaveWith(string id, int stars)
    {
        TourProgress p = new TourProgress();
        p.Record(id, stars, stars + 1);
        return p.ToJson();
    }

    [Test]
    public void SlotFiles_AreNamedProgressDashNumber()
    {
        Assert.AreEqual("progress-1.json", ProgressFile.SlotFileName(1));
        Assert.AreEqual("progress-3.json", ProgressFile.SlotFileName(3));
    }

    [Test]
    public void TheSlotCount_IsThreeInTheDataAsset()
    {
        SaveSlotSettings settings = AssetDatabase.LoadAssetAtPath<SaveSlotSettings>("Assets/Data/SaveSlots.asset");
        Assert.IsNotNull(settings, "Assets/Data/SaveSlots.asset (PizzaRush/Build Alpha makes it)");
        Assert.AreEqual(3, settings.SlotCount);
    }

    [Test]
    public void ASlot_ReadsAndWritesOnlyItsOwnFile()
    {
        SavedProgress.UseSlot(2);
        SavedProgress.Current.Record("a-1", 2, 5);
        SavedProgress.Save();
        CollectionAssert.AreEqual(new[] { "progress-2.json" }, Files, "only slot 2's file was written");

        SavedProgress.UseSlot(1);
        Assert.AreEqual(0, SavedProgress.Current.StarsOf("a-1"), "slot 1 does not see slot 2's stars");
        SavedProgress.Current.Record("a-1", 1, 1);
        SavedProgress.Save();
        SavedProgress.UseSlot(2);
        Assert.AreEqual(2, SavedProgress.Current.StarsOf("a-1"), "slot 2 keeps its own");
        Assert.AreEqual(1, SavedProgress.Load(Slot(1)).StarsOf("a-1"));
    }

    [Test]
    public void Delete_RemovesOnlyThatSlotsFile()
    {
        for (int n = 1; n <= 3; n++) Slot(n).Write(SaveWith("a-1", n));
        SavedProgress.UseSlot(2);
        Assert.AreEqual(2, SavedProgress.Current.StarsOf("a-1"));

        SavedProgress.Delete(2);
        CollectionAssert.AreEqual(new[] { "progress-1.json", "progress-3.json" }, Files);
        Assert.AreEqual(0, SavedProgress.Current.StarsOf("a-1"), "the slot in use starts fresh");
        Assert.AreEqual(1, SavedProgress.Load(Slot(1)).StarsOf("a-1"));
        Assert.AreEqual(3, SavedProgress.Load(Slot(3)).StarsOf("a-1"));
    }

    [Test]
    public void TheOldSave_BecomesSlot1_OnlyOnce()
    {
        Old.Write(SaveWith("a-1", 3));
        Assert.IsTrue(SavedProgress.MoveOldSave(Old, Slot(1), false));
        CollectionAssert.AreEqual(new[] { "progress-1.json" }, Files, "moved, not copied");
        Assert.AreEqual(3, SavedProgress.Load(Slot(1)).StarsOf("a-1"), "nothing is lost");

        // A second start: slot 1 is the players' own now; a progress.json appearing again does not overwrite it
        Slot(1).Write(SaveWith("a-1", 1));
        Old.Write(SaveWith("a-1", 3));
        SavedProgress.MoveOldSave(Old, Slot(1), false);
        Assert.AreEqual(1, SavedProgress.Load(Slot(1)).StarsOf("a-1"));
        Assert.IsNotNull(Old.Read(), "the old file is left where it is, never lost");
    }

    [Test]
    public void NoOldSave_LeavesTheSlotsAlone()
    {
        Assert.IsTrue(SavedProgress.MoveOldSave(Old, Slot(1), false));
        CollectionAssert.IsEmpty(Files);
    }

    [Test]
    public void TheOldSeenHowTo_GoesIntoSlot1()
    {
        MemoryProgressFile old = new MemoryProgressFile { Text = SaveWith("a-1", 2) };
        MemoryProgressFile slot1 = new MemoryProgressFile();
        SavedProgress.MoveOldSave(old, slot1, true);
        TourProgress p = SavedProgress.Load(slot1);
        Assert.IsTrue(p.SeenHowTo);
        Assert.AreEqual(2, p.StarsOf("a-1"));
        Assert.IsNull(old.Text);
    }

    [Test]
    public void ADamagedSlot_IsKeptAside_AndTheOthersLoad()
    {
        Slot(1).Write(SaveWith("a-1", 1));
        File.WriteAllText(Slot(2).Path, "{ \"version\": 1, \"shifts\": [ { \"id\": \"a-1\", \"sta");
        Slot(3).Write(SaveWith("a-1", 3));

        TourProgress[] loaded = new TourProgress[4];
        for (int n = 1; n <= 3; n++) Assert.DoesNotThrow(() => loaded[n] = SavedProgress.Load(Slot(n)));
        Assert.AreEqual(1, loaded[1].StarsOf("a-1"));
        Assert.AreEqual(0, loaded[2].Ids.Count(), "the damaged slot shows as empty");
        Assert.AreEqual(3, loaded[3].StarsOf("a-1"));
        Assert.AreEqual(1, Directory.GetFiles(_folder, "progress-2.broken-*.json").Length, "kept aside under its slot's name");
        Assert.IsFalse(File.Exists(Slot(2).Path));
    }

    [Test]
    public void SeenHowTo_IsPerSlot_AndSaved()
    {
        SavedProgress.UseSlot(1);
        Assert.IsFalse(SavedProgress.Current.SeenHowTo, "a new slot has not seen it");
        SavedProgress.Current.SeenHowTo = true;
        SavedProgress.Save();
        SavedProgress.UseSlot(2);
        Assert.IsFalse(SavedProgress.Current.SeenHowTo, "a new pair in slot 2 sees it once");
        Assert.IsTrue(SavedProgress.Load(Slot(1)).SeenHowTo, "slot 1 keeps it in its file");
    }

    [Test]
    public void Save_AfterTheSlotCouldNotBeRead_KeepsTheStarsInTheFile()
    {
        // Arrange: slot 1 holds 3 stars in shift A, but is held by another program when the slot is opened
        HeldFile held = new HeldFile { Text = SaveWith("naples-1", 3) };
        SavedProgress.UseFiles(n => held);
        SavedProgress.UseSlot(1);
        Assert.AreEqual(0, SavedProgress.Current.StarsOf("naples-1"), "nothing could be read");
        SavedProgress.Current.Record("naples-2", 1, 2);

        // Act: still held at the first save, readable at the second
        SavedProgress.Save();
        string whileHeld = held.Text;
        held.Locked = false;
        SavedProgress.Save();

        // Assert
        Assert.IsTrue(TourProgress.TryParse(whileHeld, out TourProgress first));
        Assert.AreEqual(3, first.StarsOf("naples-1"), "a save while the file is held writes nothing over it");
        Assert.IsTrue(TourProgress.TryParse(held.Text, out TourProgress saved));
        Assert.AreEqual(3, saved.StarsOf("naples-1"), "the stars already in the file are kept");
        Assert.AreEqual(1, saved.StarsOf("naples-2"), "this session's result is added to them");
    }

    [Test]
    public void MoveOldSeenHowTo_WhenSlot1CannotBeRead_LeavesItAlone_AndTriesAgainLater()
    {
        // Arrange
        HeldFile slot1 = new HeldFile { Text = SaveWith("naples-1", 3) };

        // Act
        bool moved = SavedProgress.MoveOldSave(Old, slot1, true);

        // Assert
        Assert.IsFalse(moved, "false keeps the old how-to flag for next time");
        slot1.Locked = false;
        Assert.IsTrue(TourProgress.TryParse(slot1.Text, out TourProgress p));
        Assert.AreEqual(3, p.StarsOf("naples-1"), "slot 1's stars are untouched");
    }

    [Test]
    public void ASaveFromStory019_ReadsAsNotSeen()
    {
        Assert.IsTrue(TourProgress.TryParse("{ \"version\": 1, \"shifts\": [] }", out TourProgress p));
        Assert.IsFalse(p.SeenHowTo);
    }
}
