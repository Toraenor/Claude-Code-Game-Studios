using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The game's sound effects and music beds (design/art/alpha-ui-style.md, sound notes).</summary>
public enum Sfx
{
    UiMove, UiSelect, UiBack, UiToggle, Honk, Crash, Bump, Land, Pickup, Place, Splat, OvenDing, Delivery,
    Win, Fail, Tick, Go, Squeak, Boost, Pause,
}

/// <summary>
/// Synthesises every clip in code (no audio files ship with the alpha): plucks, honks, noise bursts and short
/// melodies from sines, saws and noise with exponential envelopes. Clips are built once, on first use, and cached.
/// Deterministic: the noise comes from a fixed-seed generator.
/// </summary>
public static class SfxBank
{
    private const int Rate = 44100;
    private static readonly Dictionary<Sfx, AudioClip> Cache = new Dictionary<Sfx, AudioClip>();
    private static AudioClip _menuMusic, _driveMusic, _engine;

    /// <summary>The clip for a sound, built on first request.</summary>
    public static AudioClip Get(Sfx id)
    {
        if (!Cache.TryGetValue(id, out AudioClip clip) || clip == null)
        {
            clip = Build(id);
            Cache[id] = clip;
        }
        return clip;
    }

    /// <summary>The calm main-menu loop (about 16 s).</summary>
    public static AudioClip MenuMusic => _menuMusic != null ? _menuMusic : _menuMusic = Music("MenuMusic", 96f, false);
    /// <summary>The busy driving loop (about 12 s).</summary>
    public static AudioClip DriveMusic => _driveMusic != null ? _driveMusic : _driveMusic = Music("DriveMusic", 132f, true);

    /// <summary>A seamless 1 s engine loop at about 55 Hz; pitch it with AudioSource.pitch.</summary>
    public static AudioClip EngineLoop
    {
        get
        {
            if (_engine != null) return _engine;
            float[] d = new float[Rate];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float v = Saw(55f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 27.5f * t) * 0.3f;
                d[i] = v * 0.5f;
            }
            return _engine = Make("Engine", d, 1f);
        }
    }

    private static AudioClip Build(Sfx id)
    {
        var rng = new System.Random((int)id * 7919 + 13);
        switch (id)
        {
            case Sfx.UiMove: return Tone(id, 0.07f, 720f, 720f, 0.5f, 40f, Wave.Sine);
            case Sfx.UiSelect: return Seq(id, 0.07f, Wave.Triangle, 0.55f, 660f, 990f);
            case Sfx.UiBack: return Seq(id, 0.07f, Wave.Triangle, 0.5f, 660f, 440f);
            case Sfx.UiToggle: return Tone(id, 0.09f, 540f, 810f, 0.5f, 25f, Wave.Triangle);
            case Sfx.Pause: return Seq(id, 0.09f, Wave.Sine, 0.5f, 523f, 392f);
            case Sfx.Honk: return Mix(id, 0.38f, (t, n) => Sq(311f * t) * 0.5f + Sq(392f * t) * 0.5f, 0.35f, 0.01f, 9f);
            case Sfx.Crash: return Mix(id, 0.7f, (t, n) => (Noise(rng) * 0.8f + Mathf.Sin(2f * Mathf.PI * (90f - 50f * t) * t) * 1.2f), 0.7f, 0.002f, 5.5f);
            case Sfx.Bump: return Mix(id, 0.25f, (t, n) => Mathf.Sin(2f * Mathf.PI * (140f - 90f * t) * t) + Noise(rng) * 0.15f, 0.7f, 0.002f, 14f);
            case Sfx.Land: return Mix(id, 0.3f, (t, n) => Mathf.Sin(2f * Mathf.PI * (110f - 60f * t) * t) + Noise(rng) * 0.2f, 0.7f, 0.002f, 11f);
            case Sfx.Pickup: return Seq(id, 0.06f, Wave.Triangle, 0.5f, 587f, 784f);
            case Sfx.Place: return Mix(id, 0.12f, (t, n) => Mathf.Sin(2f * Mathf.PI * (220f - 100f * t) * t) + Noise(rng) * 0.1f, 0.6f, 0.001f, 28f);
            case Sfx.Splat: return Mix(id, 0.3f, (t, n) => Noise(rng) * Mathf.Sin(2f * Mathf.PI * (300f - 400f * t) * t) , 0.7f, 0.002f, 12f);
            case Sfx.OvenDing: return Tone(id, 0.9f, 1760f, 1760f, 0.5f, 5f, Wave.Sine);
            case Sfx.Delivery: return Seq(id, 0.09f, Wave.Triangle, 0.55f, 523f, 659f, 784f, 1046f);
            case Sfx.Win: return Seq(id, 0.16f, Wave.Triangle, 0.6f, 523f, 659f, 784f, 659f, 784f, 1046f);
            case Sfx.Fail: return Seq(id, 0.22f, Wave.Saw, 0.4f, 392f, 349f, 311f, 220f);
            case Sfx.Tick: return Tone(id, 0.1f, 880f, 880f, 0.5f, 22f, Wave.Sine);
            case Sfx.Go: return Tone(id, 0.35f, 1320f, 1320f, 0.55f, 7f, Wave.Triangle);
            case Sfx.Squeak: return Tone(id, 0.14f, 900f, 1500f, 0.4f, 12f, Wave.Triangle);
            case Sfx.Boost: return Mix(id, 0.5f, (t, n) => (Noise(rng) * 0.5f + Saw((200f + 900f * t) * t) * 0.6f), 0.5f, 0.02f, 4f);
            default: return Tone(id, 0.1f, 440f, 440f, 0.5f, 20f, Wave.Sine);
        }
    }

    private enum Wave { Sine, Triangle, Saw }

    private static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase + 0.5f));
    private static float Sq(float phase) => phase - Mathf.Floor(phase) < 0.5f ? 1f : -1f;
    private static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

    private static float Osc(Wave w, float phase)
    {
        switch (w)
        {
            case Wave.Triangle: return 2f * Mathf.Abs(Saw(phase)) - 1f;
            case Wave.Saw: return Saw(phase);
            default: return Mathf.Sin(2f * Mathf.PI * phase);
        }
    }

    /// <summary>One gliding note with an exponential decay.</summary>
    private static AudioClip Tone(Sfx id, float seconds, float f0, float f1, float gain, float decay, Wave wave)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += Mathf.Lerp(f0, f1, t) / Rate;
            float env = Mathf.Exp(-decay * i / Rate) * Mathf.Min(1f, i / (0.003f * Rate));
            d[i] = Osc(wave, phase) * env * gain;
        }
        return Make(id.ToString(), d, 1f);
    }

    /// <summary>A run of notes, each a short pluck, the last one ringing longer.</summary>
    private static AudioClip Seq(Sfx id, float step, Wave wave, float gain, params float[] freqs)
    {
        int per = (int)(step * Rate);
        int tail = (int)(step * 2.5f * Rate);
        float[] d = new float[per * (freqs.Length - 1) + tail];
        for (int k = 0; k < freqs.Length; k++)
        {
            int len = k == freqs.Length - 1 ? tail : per * 2;
            float phase = 0f;
            for (int i = 0; i < len && per * k + i < d.Length; i++)
            {
                phase += freqs[k] / Rate;
                float env = Mathf.Exp(-14f * i / Rate) * Mathf.Min(1f, i / (0.003f * Rate));
                d[per * k + i] += Osc(wave, phase) * env * gain * 0.7f;
            }
        }
        return Make(id.ToString(), d, 1f);
    }

    /// <summary>A free-form clip: fn(timeSeconds, index) is shaped by an attack and exponential decay.</summary>
    private static AudioClip Mix(Sfx id, float seconds, Func<float, int, float> fn, float gain, float attack, float decay)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Min(1f, t / Mathf.Max(attack, 0.0005f)) * Mathf.Exp(-decay * t);
            d[i] = Mathf.Clamp(fn(t, i) * env * gain, -1f, 1f);
        }
        return Make(id.ToString(), d, 1f);
    }

    private static AudioClip Make(string name, float[] data, float peak)
    {
        AudioClip clip = AudioClip.Create("sfx_" + name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ---- Music: a bass line and a marimba-like melody over a four-chord loop ----
    private static AudioClip Music(string name, float bpm, bool busy)
    {
        float beat = 60f / bpm;
        int bars = 4;
        int n = (int)(bars * 4 * beat * Rate);
        float[] d = new float[n];
        // C - Am - F - G in C major, as bass roots and chord tones (MIDI)
        int[] roots = { 48, 45, 41, 43 };
        int[][] chords = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } };
        int[] tune = { 0, 2, 1, 2, 0, 1, 2, 1 };
        for (int bar = 0; bar < bars; bar++)
        {
            for (int b = 0; b < 4; b++)
            {
                float start = (bar * 4 + b) * beat;
                Pluck(d, start, Hz(roots[bar]), beat * (busy ? 0.9f : 1.8f), 0.28f, Wave.Triangle);
                if (busy || b % 2 == 0)
                {
                    int note = chords[bar][tune[(bar * 4 + b) % tune.Length] % 3] + 12;
                    Pluck(d, start + beat * 0.5f, Hz(note), beat * 1.2f, 0.2f, Wave.Sine);
                }
                if (busy) Pluck(d, start, Hz(chords[bar][(b + 1) % 3]), beat * 0.4f, 0.08f, Wave.Sine);
            }
        }
        // Fade the join so the loop is seamless
        int fade = (int)(0.01f * Rate);
        for (int i = 0; i < fade; i++) { float f = i / (float)fade; d[i] *= f; d[n - 1 - i] *= f; }
        return Make(name, d, 1f);
    }

    private static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    private static void Pluck(float[] d, float startSec, float freq, float lengthSec, float gain, Wave wave)
    {
        int s = (int)(startSec * Rate);
        int len = (int)(lengthSec * Rate);
        float phase = 0f;
        for (int i = 0; i < len && s + i < d.Length; i++)
        {
            phase += freq / Rate;
            float t = i / (float)Rate;
            float env = Mathf.Exp(-5f * t / Mathf.Max(lengthSec, 0.05f)) * Mathf.Min(1f, i / (0.004f * Rate));
            d[s + i] += (Osc(wave, phase) + 0.25f * Osc(Wave.Sine, phase * 2f)) * env * gain;
        }
    }
}
