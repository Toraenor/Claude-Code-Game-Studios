using System;
using UnityEngine;

/// <summary>
/// Player settings that outlive a run, stored in PlayerPrefs (design/ux/alpha-player-flow.md, Settings).
/// Everything that reads a setting reads it here; everything that changes one calls a setter, which saves it,
/// applies it (fullscreen) and raises <see cref="Changed"/>. Defaults are the values in the constants below.
/// </summary>
public static class GameSettings
{
    private const string MasterKey = "pr.volume.master";
    private const string MusicKey = "pr.volume.music";
    private const string SfxKey = "pr.volume.sfx";
    private const string ReduceKey = "pr.reduceEffects";
    private const string FullscreenKey = "pr.fullscreen";
    private const string SeenHowToKey = "pr.seenHowTo";

    /// <summary>Default master, music and sfx volume (0..1).</summary>
    public const float DefaultMaster = 0.8f, DefaultMusic = 0.6f, DefaultSfx = 0.9f;

    /// <summary>Raised after any setting changed.</summary>
    public static event Action Changed;

    /// <summary>Master volume 0..1.</summary>
    public static float Master { get => PlayerPrefs.GetFloat(MasterKey, DefaultMaster); set => SetFloat(MasterKey, value); }
    /// <summary>Music volume 0..1.</summary>
    public static float Music { get => PlayerPrefs.GetFloat(MusicKey, DefaultMusic); set => SetFloat(MusicKey, value); }
    /// <summary>Sound-effects volume 0..1.</summary>
    public static float Sfx { get => PlayerPrefs.GetFloat(SfxKey, DefaultSfx); set => SetFloat(SfxKey, value); }

    /// <summary>
    /// Reduce effects (art bible Section 7): no camera shake, no hit-stop, no film grain pulse, no UI bounce.
    /// </summary>
    public static bool ReduceEffects { get => PlayerPrefs.GetInt(ReduceKey, 0) == 1; set => SetInt(ReduceKey, value ? 1 : 0); }

    /// <summary>Fullscreen window mode.</summary>
    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set { SetInt(FullscreenKey, value ? 1 : 0); ApplyFullscreen(); }
    }

    /// <summary>True once the first-run How to Play cards were shown.</summary>
    public static bool SeenHowTo { get => PlayerPrefs.GetInt(SeenHowToKey, 0) == 1; set => SetInt(SeenHowToKey, value ? 1 : 0); }

    /// <summary>Applies the saved settings that need pushing into Unity (call once at startup).</summary>
    public static void ApplyAll()
    {
        if (PlayerPrefs.HasKey(FullscreenKey)) ApplyFullscreen();
        AudioListener.volume = Master;
    }

    /// <summary>Back to the defaults (the Reset button of the settings screen).</summary>
    public static void ResetToDefaults()
    {
        PlayerPrefs.DeleteKey(MasterKey); PlayerPrefs.DeleteKey(MusicKey); PlayerPrefs.DeleteKey(SfxKey);
        PlayerPrefs.DeleteKey(ReduceKey); PlayerPrefs.DeleteKey(FullscreenKey);
        PlayerPrefs.Save();
        AudioListener.volume = Master;
        Changed?.Invoke();
    }

    private static void ApplyFullscreen()
    {
        Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    private static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        AudioListener.volume = Master;
        Changed?.Invoke();
    }

    private static void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
