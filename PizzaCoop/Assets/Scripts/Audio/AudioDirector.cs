using UnityEngine;

/// <summary>
/// Plays the game's sound: a small pool of one-shot sources, one music source and the volume settings.
/// One instance per scene, from the AudioDirector prefab (Assets/Prefabs/AudioDirector.prefab). Other scripts call
/// the static <see cref="Play"/> / <see cref="PlayMusic"/>; nothing happens if the scene has no director.
/// Master volume is applied through AudioListener.volume; music and sfx volumes here.
/// </summary>
public class AudioDirector : MonoBehaviour
{
    [Tooltip("How many one-shots can overlap.")]
    [SerializeField] private int _voices = 10;
    [Tooltip("Seconds a music change takes to fade.")]
    [SerializeField] private float _musicFade = 0.6f;

    private static AudioDirector _instance;
    private AudioSource[] _pool;
    private int _next;
    private AudioSource _music;
    private AudioClip _wanted;
    private float _fadeVolume = 1f;

    private void Awake()
    {
        _instance = this;
        SfxBank.Warmup();   // render the sound design on a worker thread
        GameSettings.ApplyAll();
        _pool = new AudioSource[Mathf.Max(2, _voices)];
        for (int i = 0; i < _pool.Length; i++) _pool[i] = NewSource(false);
        _music = NewSource(true);
        GameSettings.Changed += ApplyVolumes;
        ApplyVolumes();
    }

    private void OnDestroy()
    {
        GameSettings.Changed -= ApplyVolumes;
        if (_instance == this) _instance = null;
    }

    private AudioSource NewSource(bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        return s;
    }

    /// <summary>Plays a one-shot sound effect (2D). Pitch varies a little unless fixed.</summary>
    public static void Play(Sfx id, float volume = 1f, float pitch = 1f)
    {
        if (_instance == null) return;
        _instance.PlayInternal(id, volume, pitch);
    }

    /// <summary>Crossfades to a music bed (null stops the music).</summary>
    public static void PlayMusic(AudioClip clip)
    {
        if (_instance != null) _instance._wanted = clip;
    }

    /// <summary>The current music bed.</summary>
    public static AudioClip CurrentMusic => _instance != null ? _instance._wanted : null;

    private void PlayInternal(Sfx id, float volume, float pitch)
    {
        AudioSource s = _pool[_next];
        _next = (_next + 1) % _pool.Length;
        s.clip = SfxBank.Get(id);
        s.volume = GameSettings.Sfx * volume;
        s.pitch = pitch;
        s.Play();
    }

    private void ApplyVolumes()
    {
        _music.volume = GameSettings.Music * _fadeVolume * 0.6f;
    }

    private void Update()
    {
        // Fade out the old bed, switch, fade in the new one (unscaled: the pause menu keeps the music going)
        float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, _musicFade);
        if (_music.clip != _wanted)
        {
            _fadeVolume = Mathf.MoveTowards(_fadeVolume, 0f, step);
            if (_fadeVolume <= 0f)
            {
                _music.clip = _wanted;
                if (_wanted != null) _music.Play(); else _music.Stop();
            }
        }
        else _fadeVolume = Mathf.MoveTowards(_fadeVolume, 1f, step);
        ApplyVolumes();
    }
}
