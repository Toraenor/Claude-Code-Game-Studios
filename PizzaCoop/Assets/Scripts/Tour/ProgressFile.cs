using System;
using System.IO;
using UnityEngine;

/// <summary>Where the progress is kept (story 019). Behind this interface so tests never touch the real save.</summary>
public interface IProgressFile
{
    /// <summary>The saved text, or null when there is no save yet.</summary>
    string Read();
    /// <summary>Replaces the save with this text.</summary>
    void Write(string text);
    /// <summary>Keeps an unreadable save aside under another name, so a fresh one can start.</summary>
    void SetAside();
    /// <summary>Removes the save (story 037, deleting a slot). Nothing happens when there is none.</summary>
    void Delete();
}

/// <summary>
/// A save file in a folder (the player's data folder in the game). A write goes to a temporary file first, which is
/// then swapped in, so a crash while saving leaves the old file whole. An unreadable file is renamed
/// <c>&lt;name&gt;.broken-&lt;date&gt;.json</c> (<c>progress-2.broken-20261220-153000.json</c>).
/// </summary>
public class ProgressFile : IProgressFile
{
    /// <summary>The single save of story 019, before the slots; moved into slot 1 (<see cref="SavedProgress.MoveOldSave"/>).</summary>
    public const string OldFileName = "progress.json";

    /// <summary>The file name of a save slot (story 037): <c>progress-1.json</c>, <c>progress-2.json</c>...</summary>
    public static string SlotFileName(int slot) => "progress-" + slot + ".json";

    private readonly string _folder;
    private readonly string _name;

    /// <summary>The save named <paramref name="fileName"/> in <paramref name="folder"/>.</summary>
    public ProgressFile(string folder, string fileName)
    {
        _folder = folder;
        _name = fileName;
    }

    /// <summary>Full path of the save.</summary>
    public string Path => System.IO.Path.Combine(_folder, _name);

    /// <inheritdoc/>
    public string Read() => File.Exists(Path) ? File.ReadAllText(Path) : null;

    /// <inheritdoc/>
    public void Write(string text)
    {
        Directory.CreateDirectory(_folder);
        string temp = Path + ".tmp";
        // Flushed to the disk before the swap, so a power cut cannot swap in an empty file
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (!File.Exists(Path)) { File.Move(temp, Path); return; }
        try { File.Replace(temp, Path, null); }
        catch (IOException)
        {
            // Another program holds the save (antivirus, cloud sync, a backup): copy over it instead
            File.Copy(temp, Path, true);
            File.Delete(temp);
        }
    }

    /// <inheritdoc/>
    public void SetAside()
    {
        if (!File.Exists(Path)) return;
        string stem = System.IO.Path.GetFileNameWithoutExtension(_name) + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string aside = System.IO.Path.Combine(_folder, stem + ".json");
        for (int n = 2; File.Exists(aside); n++) aside = System.IO.Path.Combine(_folder, stem + "-" + n + ".json");
        File.Move(Path, aside);
    }

    /// <inheritdoc/>
    public void Delete()
    {
        if (File.Exists(Path)) File.Delete(Path);
        if (File.Exists(Path + ".tmp")) File.Delete(Path + ".tmp");   // left by a save cut short
    }
}

/// <summary>A save kept in memory: for tests, so they never touch the player's file.</summary>
public class MemoryProgressFile : IProgressFile
{
    /// <summary>The saved text (null = no save).</summary>
    public string Text;
    /// <summary>What was set aside last, or null.</summary>
    public string Aside;

    /// <inheritdoc/>
    public string Read() => Text;
    /// <inheritdoc/>
    public void Write(string text) => Text = text;
    /// <inheritdoc/>
    public void SetAside() { Aside = Text; Text = null; }
    /// <inheritdoc/>
    public void Delete() => Text = null;
}

/// <summary>Save slots kept in memory (story 037): for tests, so they never touch the player's files.</summary>
public class MemorySaveSlots
{
    private readonly System.Collections.Generic.Dictionary<int, MemoryProgressFile> _files = new System.Collections.Generic.Dictionary<int, MemoryProgressFile>();

    /// <summary>The file of a slot, made empty the first time it is asked for. Pass to <see cref="SavedProgress.UseFiles"/>.</summary>
    public MemoryProgressFile File(int slot) => _files.TryGetValue(slot, out MemoryProgressFile f) ? f : _files[slot] = new MemoryProgressFile();
}

/// <summary>
/// The progress of this session (stories 019 and 037): the save slot picked on the slot picker, read once from its file
/// and written back as soon as a shift ends. Each slot is its own file, <c>progress-N.json</c>, in the player's data
/// folder. Nothing here throws: a missing file starts fresh; an unreadable one is set aside and that slot starts fresh.
/// Reset on entering Play, as the project skips the domain reload; the picked slot thus crosses scene changes only.
/// </summary>
public static class SavedProgress
{
    private static Func<int, IProgressFile> _files;
    private static int _slot;
    private static TourProgress _current;
    // True when the slot's file could not be read (held by another program): saving then must not write a fresh
    // progress over the stars still in the file.
    private static bool _readFailed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _files = null;
        _slot = 0;
        _current = null;
        _readFailed = false;
    }

    /// <summary>
    /// The folder of the saves: the player's data folder. In the editor it is an "Editor" folder inside it, so pressing
    /// Play never reads or overwrites the saves of a built game.
    /// </summary>
    public static string Folder =>
#if UNITY_EDITOR
        System.IO.Path.Combine(Application.persistentDataPath, "Editor");
#else
        Application.persistentDataPath;
#endif

    /// <summary>
    /// The slot in use (1-based): the one picked this session, else the last one used on this PC (the game scene
    /// started on its own in the editor).
    /// </summary>
    public static int Slot => _slot > 0 ? _slot : Math.Max(1, GameSettings.LastSlot);

    /// <summary>
    /// The file of a slot. The first time the player's files are asked for in a session, the single save of story 019
    /// is moved into slot 1 (<see cref="MoveOldSave"/>).
    /// </summary>
    public static IProgressFile FileOf(int slot)
    {
        if (_files == null)
        {
            string folder = Folder;
            _files = n => new ProgressFile(folder, ProgressFile.SlotFileName(n));
            if (MoveOldSave(new ProgressFile(folder, ProgressFile.OldFileName), _files(1), GameSettings.OldSeenHowTo))
                GameSettings.ForgetOldSeenHowTo();
        }
        return _files(slot);
    }

    /// <summary>The file of the slot in use.</summary>
    public static IProgressFile File => FileOf(Slot);

    /// <summary>Uses other files for the slots (tests), or the player's files again with null. No slot is picked any more.</summary>
    public static void UseFiles(Func<int, IProgressFile> fileOfSlot)
    {
        _files = fileOfSlot;
        _slot = 0;
        _current = null;
        _readFailed = false;
    }

    /// <summary>Picks the slot the session plays in (the slot picker). Its progress is read again from its file.</summary>
    public static void UseSlot(int slot)
    {
        _slot = Math.Max(1, slot);
        _current = null;
        _readFailed = false;
    }

    /// <summary>The progress of the slot in use, read from its file the first time it is asked for.</summary>
    public static TourProgress Current
    {
        get
        {
            if (_current == null) _current = Load(File, out _readFailed);
            return _current;
        }
    }

    /// <summary>Reads a save; never throws. Missing: fresh. Unreadable: set aside, fresh.</summary>
    public static TourProgress Load(IProgressFile file) => Load(file, out _);

    /// <summary>
    /// Reads a save; never throws. Missing: fresh. Unreadable: set aside, fresh. <paramref name="readFailed"/> is true
    /// when the file could not be read at all (held by another program): it is left as it is, and the fresh progress
    /// returned must not be written over it.
    /// </summary>
    public static TourProgress Load(IProgressFile file, out bool readFailed)
    {
        readFailed = false;
        string text;
        try { text = file.Read(); }
        catch (Exception e)
        {
            Debug.LogWarning("SavedProgress: could not read the save (" + e.Message + "); playing on without it for now.");
            readFailed = true;
            return new TourProgress();
        }
        if (text == null) return new TourProgress();
        if (TourProgress.TryParse(text, out TourProgress progress)) return progress;
        try { file.SetAside(); }
        catch (Exception e) { Debug.LogWarning("SavedProgress: could not set the unreadable save aside (" + e.Message + ")."); }
        Debug.LogWarning("SavedProgress: the save could not be read; it was kept aside and a fresh one starts.");
        return new TourProgress();
    }

    /// <summary>Writes the progress of the slot in use now; a failure is logged, never thrown.</summary>
    public static void Save()
    {
        TourProgress progress = Current;
        if (_readFailed)
        {
            // The file could not be read when the slot was opened: read it again and add this session's results to
            // it, rather than writing a fresh progress over the stars it holds.
            TourProgress saved = Load(File, out bool stillFailed);
            if (stillFailed)
            {
                Debug.LogWarning("SavedProgress: the save still cannot be read; this result is not saved, so the stars in the file are kept.");
                return;
            }
            foreach (string id in progress.Ids) saved.Record(id, progress.StarsOf(id), progress.DeliveriesOf(id));
            saved.SeenHowTo |= progress.SeenHowTo;
            _current = progress = saved;
            _readFailed = false;
        }
        try { File.Write(progress.ToJson()); }
        catch (Exception e) { Debug.LogWarning("SavedProgress: could not save (" + e.Message + ")."); }
    }

    /// <summary>Removes one slot's file (the slot picker's Delete). The other slots are not touched. Never throws.</summary>
    public static void Delete(int slot)
    {
        try { FileOf(slot).Delete(); }
        catch (Exception e) { Debug.LogWarning("SavedProgress: could not delete slot " + slot + " (" + e.Message + ")."); }
        if (slot == Slot) { _current = null; _readFailed = false; }
    }

    /// <summary>
    /// Story 037: the single save of story 019 (<paramref name="old"/>) becomes slot 1 when slot 1 has no file yet, then
    /// is removed, so it moves only once and nothing is lost. When the PC had seen the how-to (<paramref name="seenHowTo"/>,
    /// the old PlayerPrefs flag), slot 1 is marked as having seen it. Never throws; false when a file could not be read
    /// or written (the caller then keeps the old flag to try again next time).
    /// </summary>
    public static bool MoveOldSave(IProgressFile old, IProgressFile slot1, bool seenHowTo)
    {
        try
        {
            string text = old.Read();
            if (text != null && slot1.Read() == null)
            {
                slot1.Write(text);
                old.Delete();
            }
            if (seenHowTo)
            {
                // Read directly, not through Load: a read failure must reach the catch below, not turn slot 1 into a
                // fresh progress written over its stars. An unparseable slot 1 is left for Load to set aside later.
                string slotText = slot1.Read();
                TourProgress progress = new TourProgress();
                if (slotText == null || TourProgress.TryParse(slotText, out progress))
                {
                    if (!progress.SeenHowTo)
                    {
                        progress.SeenHowTo = true;
                        slot1.Write(progress.ToJson());
                    }
                }
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("SavedProgress: could not move the old save into slot 1 (" + e.Message + ").");
            return false;
        }
    }
}
