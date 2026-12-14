using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Turns the synthesised sound design (<see cref="SfxSynth"/>) into cached AudioClips. The sounds are rendered on a worker
/// thread as soon as <see cref="Warmup"/> is called (the AudioDirector does it when a scene starts), so the long music loops
/// never stall a frame; a clip asked for before its render is done is rendered on the spot.
/// </summary>
public static class SfxBank
{
    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
    private static readonly ConcurrentDictionary<string, float[]> Raw = new ConcurrentDictionary<string, float[]>();
    private static Task _warm;

    /// <summary>Starts rendering every sound in the background (once).</summary>
    public static void Warmup()
    {
        if (_warm != null) return;
        _warm = Task.Run(() =>
        {
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx))) Raw[id.ToString()] = SfxSynth.Render(id);
            Raw["engine"] = SfxSynth.EngineLoop();
            Raw["drive"] = SfxSynth.DriveMusic();
            Raw["menu"] = SfxSynth.MenuMusic();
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
        if (!Raw.TryGetValue(key, out float[] data)) data = render();
        clip = AudioClip.Create("sfx_" + key, data.Length / channels, channels, SfxSynth.Rate, false);
        clip.SetData(data, 0);
        Cache[key] = clip;
        return clip;
    }
}
