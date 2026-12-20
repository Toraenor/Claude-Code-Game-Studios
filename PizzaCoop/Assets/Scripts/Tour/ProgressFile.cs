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
}

/// <summary>
/// The save file in a folder (the player's data folder in the game). A write goes to a temporary file first, which is
/// then swapped in, so a crash while saving leaves the old file whole. An unreadable file is renamed
/// <c>progress.broken-&lt;date&gt;.json</c>.
/// </summary>
public class ProgressFile : IProgressFile
{
    /// <summary>The file's name.</summary>
    public const string FileName = "progress.json";

    private readonly string _folder;

    /// <summary>The save in <paramref name="folder"/>.</summary>
    public ProgressFile(string folder) => _folder = folder;

    /// <summary>Full path of the save.</summary>
    public string Path => System.IO.Path.Combine(_folder, FileName);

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
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string aside = System.IO.Path.Combine(_folder, "progress.broken-" + stamp + ".json");
        for (int n = 2; File.Exists(aside); n++) aside = System.IO.Path.Combine(_folder, "progress.broken-" + stamp + "-" + n + ".json");
        File.Move(Path, aside);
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
}

/// <summary>
/// The progress of this session (story 019), read once from the save file and written back as soon as a shift ends.
/// Nothing here throws: a missing file starts fresh; an unreadable one is set aside and the game starts fresh. Reset on
/// entering Play, as the project skips the domain reload.
/// </summary>
public static class SavedProgress
{
    private static IProgressFile _file;
    private static TourProgress _current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _file = null;
        _current = null;
    }

    /// <summary>
    /// The file in use: the player's data folder unless <see cref="Use"/> chose another. In the editor it is an
    /// "Editor" folder inside it, so pressing Play never reads or overwrites the save of a built game.
    /// </summary>
    public static IProgressFile File => _file ??= new ProgressFile(
#if UNITY_EDITOR
        System.IO.Path.Combine(Application.persistentDataPath, "Editor")
#else
        Application.persistentDataPath
#endif
    );

    /// <summary>Uses another file (tests), or the player's file again with null. The progress is read again.</summary>
    public static void Use(IProgressFile file)
    {
        _file = file;
        _current = null;
    }

    /// <summary>The progress, read from the file the first time it is asked for.</summary>
    public static TourProgress Current => _current ??= Load(File);

    /// <summary>Reads a save; never throws. Missing: fresh. Unreadable: set aside, fresh.</summary>
    public static TourProgress Load(IProgressFile file)
    {
        string text;
        try { text = file.Read(); }
        catch (Exception e)
        {
            Debug.LogWarning("SavedProgress: could not read the save (" + e.Message + "); starting fresh.");
            return new TourProgress();
        }
        if (text == null) return new TourProgress();
        if (TourProgress.TryParse(text, out TourProgress progress)) return progress;
        try { file.SetAside(); }
        catch (Exception e) { Debug.LogWarning("SavedProgress: could not set the unreadable save aside (" + e.Message + ")."); }
        Debug.LogWarning("SavedProgress: the save could not be read; it was kept aside and a fresh one starts.");
        return new TourProgress();
    }

    /// <summary>Writes the progress now; a failure is logged, never thrown.</summary>
    public static void Save()
    {
        try { File.Write(Current.ToJson()); }
        catch (Exception e) { Debug.LogWarning("SavedProgress: could not save (" + e.Message + ")."); }
    }

    /// <summary>Forgets every result and saves (Settings, Reset progress).</summary>
    public static void Reset()
    {
        Current.Clear();
        Save();
    }
}
