using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Serves the game's sounds: recordings in Resources/Audio (CC0, see design/audio/credits.md) win, and the synthesised
/// design (<see cref="SfxSynth"/>) is the fallback for any that is missing. Cached as AudioClips. The sounds are rendered on a worker
/// thread as soon as <see cref="Warmup"/> is called (the AudioDirector does it when a scene starts), so the long music loops
/// never stall a frame; a clip asked for before its render is done is rendered on the spot.
/// </summary>
public static class SfxBank
{
    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
    private static readonly ConcurrentDictionary<string, float[]> Raw = new ConcurrentDictionary<string, float[]>();
    private static Task _warm;

    private static bool Clip(string key)
    {
        if (Cache.TryGetValue(key, out AudioClip c) && c != null) return true;
        c = Resources.Load<AudioClip>("Audio/" + FileName(key));
        if (c != null) Cache[key] = c;
        return c != null;
    }

    private static string FileName(string key) => key == "engine" ? "engine" : key == "menu" ? "music_menu" : key == "drive" ? "music_drive" : "sfx_" + key;

    /// <summary>Starts rendering every sound in the background (once).</summary>
    public static void Warmup()
    {
        if (_warm != null) return;
        var recorded = new HashSet<string>();   // checked here: Resources is main-thread only
        foreach (Sfx id in System.Enum.GetValues(typeof(Sfx))) if (Clip(id.ToString())) recorded.Add(id.ToString());
        foreach (string key in new[] { "engine", "drive", "menu" }) if (Clip(key)) recorded.Add(key);
        bool HasFile(string key) => recorded.Contains(key);
        _warm = Task.Run(() =>
        {
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx))) if (!HasFile(id.ToString())) Raw[id.ToString()] = SfxSynth.Render(id);
            if (!HasFile("engine")) Raw["engine"] = SfxSynth.EngineLoop();
            if (!HasFile("drive")) Raw["drive"] = SfxSynth.DriveMusic();
            if (!HasFile("menu")) Raw["menu"] = SfxSynth.MenuMusic();
        });
    }

    /// <summary>The clip for a sound, built on first request.</summary>
    public static AudioClip Get(Sfx id) => Clip(id.ToString(), 1, () => SfxSynth.Render(id));

    /// <summary>The calm main-menu loop (24 s, stereo).</summary>
    public static AudioClip MenuMusic => Clip("menu", 2, SfxSynth.MenuMusic);
    /// <summary>The busy driving loop (16 s, stereo).</summary>
    public static AudioClip DriveMusic => Clip("drive", 2, SfxSynth.DriveMusic);
    /// <summary>A seamless 1 s engine loop; pitch it with AudioSource.pitch.</summary>
    public static AudioClip EngineLoop => Clip("engine", 1, SfxSynth.EngineLoop);

    private static AudioClip Clip(string key, int channels, System.Func<float[]> render)
    {
        if (Cache.TryGetValue(key, out AudioClip clip) && clip != null) return clip;
        clip = Resources.Load<AudioClip>("Audio/" + FileName(key));   // recorded asset first
        if (clip != null) { Cache[key] = clip; return clip; }
        if (!Raw.TryGetValue(key, out float[] data)) data = render();
        clip = AudioClip.Create("sfx_" + key, data.Length / channels, channels, SfxSynth.Rate, false);
        clip.SetData(data, 0);
        Cache[key] = clip;
        return clip;
    }
}
