using System;
using System.Collections.Generic;

/// <summary>The game's sound effects (rendered by <see cref="SfxSynth"/>, played by <see cref="AudioDirector"/>).</summary>
public enum Sfx
{
    UiMove, UiSelect, UiBack, UiToggle, Honk, Crash, Bump, Land, Pickup, Place, Splat, OvenDing, Delivery,
    Win, Fail, Tick, Go, Squeak, Boost, Pause,
}

/// <summary>
/// The sound design, synthesised in code (no audio files ship with the game), as pure maths on float arrays so it can run
/// on a worker thread and in the offline AudioLab tool (tools/audio) that writes WAVs and spectrograms for inspection.
///
/// Palette (design/art/alpha-ui-style.md, "trattoria cartoon"): wooden marimba and glock for the interface, physically
/// modelled plucked strings (Karplus-Strong mandolin, guitar, upright bass) and reed "accordion" for the music, felt
/// percussion, brass for fanfares, layered noise + thump + metal for impacts. Everything is deterministic (fixed seeds).
/// </summary>
public static class SfxSynth
{
    /// <summary>Sample rate of every clip.</summary>
    public const int Rate = 44100;
    private const double Tau = 6.283185307179586;

    // ------------------------------------------------------------------------------------------------ primitives
    private sealed class Rng
    {
        private uint _s;
        public Rng(uint seed) { _s = seed == 0 ? 1u : seed * 2654435761u + 1u; }
        /// <summary>-1..1</summary>
        public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s & 0xFFFFFF) / (float)0x800000 - 1f; }
        /// <summary>0..1</summary>
        public float Next01() => (Next() + 1f) * 0.5f;
    }

    private enum Kind { Low, High, Band, Peak }

    /// <summary>RBJ biquad.</summary>
    private struct Biquad
    {
        private float _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;
        public void Set(Kind kind, float freq, float q, float gainDb = 0f)
        {
            freq = Math.Min(Math.Max(freq, 20f), Rate * 0.45f);
            float w = (float)(Tau * freq / Rate), cw = (float)Math.Cos(w), sw = (float)Math.Sin(w), al = sw / (2f * Math.Max(q, 0.05f));
            float b0, b1, b2, a0, a1, a2;
            switch (kind)
            {
                case Kind.Low: b0 = (1 - cw) / 2; b1 = 1 - cw; b2 = b0; a0 = 1 + al; a1 = -2 * cw; a2 = 1 - al; break;
                case Kind.High: b0 = (1 + cw) / 2; b1 = -(1 + cw); b2 = b0; a0 = 1 + al; a1 = -2 * cw; a2 = 1 - al; break;
                case Kind.Band: b0 = al; b1 = 0; b2 = -al; a0 = 1 + al; a1 = -2 * cw; a2 = 1 - al; break;
                default:
                    float A = (float)Math.Pow(10.0, gainDb / 40.0);
                    b0 = 1 + al * A; b1 = -2 * cw; b2 = 1 - al * A; a0 = 1 + al / A; a1 = -2 * cw; a2 = 1 - al / A; break;
            }
            _b0 = b0 / a0; _b1 = b1 / a0; _b2 = b2 / a0; _a1 = a1 / a0; _a2 = a2 / a0;
        }
        public float Process(float x)
        {
            float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
            return y;
        }
    }

    private static float PolyBlep(float t, float dt)
    {
        if (t < dt) { t /= dt; return t + t - t * t - 1f; }
        if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
        return 0f;
    }
    private static float SawBl(float ph, float dt) => 2f * ph - 1f - PolyBlep(ph, dt);
    private static float SqBl(float ph, float dt)
    {
        float v = ph < 0.5f ? 1f : -1f;
        return v + PolyBlep(ph, dt) - PolyBlep((ph + 0.5f) % 1f, dt);
    }

    private static float[] Alloc(float seconds) => new float[(int)(seconds * Rate)];
    private static float Cents(float c) => (float)Math.Pow(2.0, c / 1200.0);
    private static float Hz(float midi) => 440f * (float)Math.Pow(2.0, (midi - 69f) / 12f);
    private static float Db(float db) => (float)Math.Pow(10.0, db / 20.0);

    /// <summary>Attack/exponential-decay amplitude.</summary>
    private static float AD(float t, float attack, float decay) => Math.Min(1f, t / Math.Max(attack, 1e-4f)) * (float)Math.Exp(-decay * t);

    private static void Fade(float[] d, float ms = 3f)
    {
        int n = Math.Min(d.Length / 2, (int)(ms * 0.001f * Rate));
        for (int i = 0; i < n; i++) { float f = i / (float)n; d[i] *= f; d[d.Length - 1 - i] *= f; }
    }

    private static void Normalize(float[] d, float peak)
    {
        float m = 0f;
        for (int i = 0; i < d.Length; i++) m = Math.Max(m, Math.Abs(d[i]));
        if (m < 1e-6f) return;
        float g = peak / m;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
    }

    private static void SoftClip(float[] d, float drive)
    {
        float norm = 1f / (float)Math.Tanh(drive);
        for (int i = 0; i < d.Length; i++) d[i] = (float)Math.Tanh(d[i] * drive) * norm;
    }

    /// <summary>Adds src into dst at a start time, wrapping around the end (so loops stay seamless).</summary>
    private static void AddAt(float[] dst, float[] src, double startSec, float gain, bool wrap)
    {
        int s = (int)(startSec * Rate);
        for (int i = 0; i < src.Length; i++)
        {
            int k = s + i;
            if (k >= dst.Length) { if (!wrap) break; k %= dst.Length; }
            if (k < 0) continue;
            dst[k] += src[i] * gain;
        }
    }

    // ------------------------------------------------------------------------------------------------ reverb
    private sealed class Comb
    {
        private readonly float[] _b; private int _i; private float _store; private readonly float _fb, _damp;
        public Comb(int size, float fb, float damp) { _b = new float[size]; _fb = fb; _damp = damp; }
        public float Process(float x)
        {
            float o = _b[_i];
            _store = o * (1f - _damp) + _store * _damp;
            _b[_i] = x + _store * _fb;
            if (++_i >= _b.Length) _i = 0;
            return o;
        }
    }
    private sealed class AllPass
    {
        private readonly float[] _b; private int _i;
        public AllPass(int size) { _b = new float[size]; }
        public float Process(float x)
        {
            float o = _b[_i];
            float y = -x + o;
            _b[_i] = x + o * 0.5f;
            if (++_i >= _b.Length) _i = 0;
            return y;
        }
    }

    /// <summary>A small room (Freeverb layout). Mixes <paramref name="wet"/> of the reverb into the signal, in place.</summary>
    private static void Reverb(float[] d, float wet, float room = 0.82f, float damp = 0.35f, int offset = 0)
    {
        int[] ct = { 1557, 1617, 1491, 1422, 1277, 1356 };
        Comb[] combs = new Comb[ct.Length];
        for (int k = 0; k < ct.Length; k++) combs[k] = new Comb(ct[k] + offset, room, damp);
        AllPass[] aps = { new AllPass(556 + offset), new AllPass(441 + offset), new AllPass(341 + offset) };
        for (int i = 0; i < d.Length; i++)
        {
            float x = d[i] * 0.15f, acc = 0f;
            for (int k = 0; k < combs.Length; k++) acc += combs[k].Process(x);
            for (int k = 0; k < aps.Length; k++) acc = aps[k].Process(acc);
            d[i] = d[i] * (1f - wet * 0.5f) + acc * wet * 0.9f;
        }
    }

    // ------------------------------------------------------------------------------------------------ voices
    /// <summary>Additive struck bar / bell: a list of partials with their own decays.</summary>
    private static void Partials(float[] d, double start, float f, float[] ratios, float[] amps, float[] decays, float len, float gain, float attack = 0.002f)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        for (int p = 0; p < ratios.Length; p++)
        {
            float fr = f * ratios[p];
            if (fr > Rate * 0.45f) continue;
            double ph = 0, w = Tau * fr / Rate;
            for (int i = 0; i < n; i++)
            {
                int k = s + i;
                if (k >= d.Length) break;
                float t = i / (float)Rate;
                d[k] += (float)Math.Sin(ph) * amps[p] * AD(t, attack, decays[p]) * gain;
                ph += w;
            }
        }
    }

    private static readonly float[] MarR = { 1f, 3.9f, 9.2f }, MarA = { 1f, 0.32f, 0.08f }, MarD = { 6f, 16f, 34f };
    private static readonly float[] GlkR = { 1f, 2.76f, 5.4f, 8.9f }, GlkA = { 1f, 0.45f, 0.22f, 0.1f }, GlkD = { 5f, 9f, 16f, 26f };
    private static readonly float[] BelR = { 1f, 2.0f, 2.76f, 5.4f, 8.93f }, BelA = { 1f, 0.55f, 0.4f, 0.22f, 0.1f }, BelD = { 1.6f, 2.4f, 3.4f, 6f, 9f };

    private static void Marimba(float[] d, double start, float f, float len, float gain, float ring = 1f)
    {
        float[] dec = { MarD[0] * ring, MarD[1] * ring, MarD[2] * ring };
        Partials(d, start, f, MarR, MarA, dec, len, gain);
    }
    private static void Glock(float[] d, double start, float f, float len, float gain) => Partials(d, start, f, GlkR, GlkA, GlkD, len, gain, 0.001f);
    private static void Bell(float[] d, double start, float f, float len, float gain) => Partials(d, start, f, BelR, BelA, BelD, len, gain, 0.0015f);

    /// <summary>Short filtered-noise burst (clicks, taps, brushes).</summary>
    private static void Noise(float[] d, Rng rng, double start, float len, float gain, Kind kind, float f0, float f1, float q, float attack, float decay)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        Biquad bq = new Biquad();
        for (int i = 0; i < n; i++)
        {
            int k = s + i;
            if (k >= d.Length) break;
            float u = i / (float)Math.Max(1, n - 1);
            if ((i & 15) == 0) bq.Set(kind, f0 * (float)Math.Pow(f1 / f0, u), q);
            d[k] += bq.Process(rng.Next()) * AD(i / (float)Rate, attack, decay) * gain;
        }
    }

    /// <summary>Pitch-gliding sine (thumps, bloops, kicks).</summary>
    private static void SineGlide(float[] d, double start, float f0, float f1, float len, float gain, float decay, float attack = 0.002f, float glideRate = 18f)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            int k = s + i;
            if (k >= d.Length) break;
            float t = i / (float)Rate;
            float f = f1 + (f0 - f1) * (float)Math.Exp(-glideRate * t);
            ph += Tau * f / Rate;
            d[k] += (float)Math.Sin(ph) * AD(t, attack, decay) * gain;
        }
    }

    /// <summary>Karplus-Strong plucked string with allpass tuning and a body-ish low-pass. brightness 0..1, loss ~0.996.</summary>
    private static void Pluck(float[] d, Rng rng, double start, float freq, float len, float gain, float brightness, float loss, float pickNoise = 0.15f)
    {
        float D = Rate / freq - 0.5f;
        int N = (int)D;
        float frac = D - N;
        if (frac < 0.5f) { N -= 1; frac += 1f; }
        float C = (1f - frac) / (1f + frac);
        float[] buf = new float[N + 2];
        float lp = 0f, a = 0.25f + 0.7f * brightness;
        for (int i = 0; i < buf.Length; i++)   // excitation: low-passed noise (a duller pluck for low brightness)
        {
            lp += (rng.Next() - lp) * a;
            buf[i] = lp * 1.8f;
        }
        int s = (int)(start * Rate), n = (int)(len * Rate), idx = 0;
        float prev = 0f, apx = 0f, apy = 0f;
        for (int i = 0; i < n; i++)
        {
            float o = buf[idx];
            float feed = 0.5f * (o + prev);
            prev = o;
            float y = C * (feed - apy) + apx;
            apx = feed; apy = y;
            buf[idx] = y * loss;
            if (++idx >= N) idx = 0;
            int k = s + i;
            if (k >= d.Length) break;
            float t = i / (float)Rate;
            d[k] += o * gain * Math.Min(1f, t / 0.0015f) * (1f + pickNoise * (float)Math.Exp(-t * 200f) * rng.Next());
        }
    }

    /// <summary>Brass / horn: detuned saws plus a square through a low-pass that opens with the note (fanfares, honk, trombone).</summary>
    private static void Horn(float[] d, double start, float f, float len, float gain, float attack = 0.04f, float release = 0.12f, float brightness = 1f, float vibratoHz = 5.5f, float vibratoDepth = 0.004f, float slideTo = 0f, float lpBase = 2.2f, float lpOpen = 5f)
    {
        int s = (int)(start * Rate), n = (int)((len + release) * Rate);
        float p1 = 0, p2 = 0, p3 = 0;
        Biquad lp = new Biquad(), formant = new Biquad();
        float c1 = Cents(-6), c2 = Cents(6);
        for (int i = 0; i < n; i++)
        {
            int k = s + i;
            if (k >= d.Length) break;
            float t = i / (float)Rate;
            float u = len > 0f ? Math.Min(1f, t / len) : 0f;
            float fr = slideTo > 0f ? f * (float)Math.Pow(slideTo / f, u * u) : f;
            fr *= 1f + vibratoDepth * (float)Math.Sin(Tau * vibratoHz * t) * Math.Min(1f, t / 0.25f);
            float env = Math.Min(1f, t / attack) * (t < len ? 1f : (float)Math.Exp(-(t - len) / (release * 0.35f)));
            float swell = Math.Min(1f, t / (attack * 2.5f));
            if ((i & 7) == 0)
            {
                lp.Set(Kind.Low, fr * (lpBase + lpOpen * swell * brightness), 0.8f);
                formant.Set(Kind.Peak, 1150f, 1.1f, 6f);
            }
            float dt = fr / Rate;
            p1 = (p1 + dt * c1) % 1f; p2 = (p2 + dt * c2) % 1f; p3 = (p3 + dt) % 1f;
            float v = SawBl(p1, dt * c1) * 0.4f + SawBl(p2, dt * c2) * 0.4f + SqBl(p3, dt) * 0.25f;
            d[k] += formant.Process(lp.Process(v)) * env * gain;
        }
    }

    /// <summary>Reed ("accordion"): three detuned saws with musette tremolo, formant-shaped; slow attack.</summary>
    private static void Reed(float[] d, double start, float f, float len, float gain, float attack = 0.07f, float release = 0.18f, float tremoloHz = 5.2f)
    {
        int s = (int)(start * Rate), n = (int)((len + release) * Rate);
        float p1 = 0, p2 = 0, p3 = 0;
        Biquad lp = new Biquad(), f1 = new Biquad(), f2 = new Biquad();
        lp.Set(Kind.Low, Math.Min(3200f, f * 7f), 0.7f);
        f1.Set(Kind.Peak, 700f, 1.2f, 5f);
        f2.Set(Kind.Peak, 1700f, 1.4f, 4f);
        float c1 = Cents(-9), c2 = Cents(9);
        for (int i = 0; i < n; i++)
        {
            int k = s + i;
            if (k >= d.Length) break;
            float t = i / (float)Rate;
            float env = Math.Min(1f, t / attack) * (t < len ? 1f : (float)Math.Exp(-(t - len) / (release * 0.3f)));
            float dt = f / Rate;
            p1 = (p1 + dt * c1) % 1f; p2 = (p2 + dt * c2) % 1f; p3 = (p3 + dt) % 1f;
            float v = SawBl(p1, dt * c1) + SawBl(p2, dt * c2) + SqBl(p3, dt) * 0.7f;
            v = f2.Process(f1.Process(lp.Process(v)));
            float trem = 1f - 0.12f + 0.12f * (float)Math.Sin(Tau * tremoloHz * t);
            d[k] += v * env * trem * gain * 0.33f;
        }
    }

    // percussion ---------------------------------------------------------------------------------------
    private static void Kick(float[] d, Rng rng, double start, float gain)
    {
        SineGlide(d, start, 150f, 46f, 0.28f, gain, 11f, 0.001f, 38f);
        Noise(d, rng, start, 0.012f, gain * 0.25f, Kind.Low, 3000f, 3000f, 0.7f, 0.0005f, 120f);
    }
    private static void Tom(float[] d, Rng rng, double start, float gain, float f = 190f)
    {
        SineGlide(d, start, f * 1.5f, f, 0.22f, gain, 14f, 0.001f, 30f);
        Noise(d, rng, start, 0.05f, gain * 0.2f, Kind.Band, 1800f, 1800f, 1.2f, 0.0005f, 70f);
    }
    private static void Brush(float[] d, Rng rng, double start, float gain, float len = 0.14f)
        => Noise(d, rng, start, len, gain, Kind.Band, 5200f, 4200f, 0.55f, 0.01f, 22f);
    private static void Shaker(float[] d, Rng rng, double start, float gain)
        => Noise(d, rng, start, 0.05f, gain, Kind.High, 6500f, 6500f, 0.7f, 0.006f, 70f);
    private static void Tambourine(float[] d, Rng rng, double start, float gain)
    {
        Noise(d, rng, start, 0.09f, gain, Kind.High, 7000f, 7000f, 0.8f, 0.002f, 45f);
        Partials(d, start, 5200f, new[] { 1f, 1.35f, 1.78f }, new[] { 0.6f, 0.5f, 0.4f }, new[] { 55f, 70f, 90f }, 0.08f, gain * 0.35f, 0.0005f);
    }
    private static void Cymbal(float[] d, Rng rng, double start, float len, float gain, float swell)
    {
        int s = (int)(start * Rate), n = (int)(len * Rate);
        Biquad hp = new Biquad(); hp.Set(Kind.High, 5200f, 0.6f);
        for (int i = 0; i < n; i++)
        {
            int k = s + i; if (k >= d.Length) break;
            float t = i / (float)Rate;
            float env = swell > 0f ? Math.Min(1f, t / swell) * (float)Math.Exp(-2.4f * Math.Max(0f, t - swell)) : AD(t, 0.002f, 4f);
            d[k] += hp.Process(rng.Next()) * env * gain;
        }
    }

    // ------------------------------------------------------------------------------------------------ one-shots
    /// <summary>The finished mono clip for a one-shot sound, normalised so the effects sit at a consistent level.</summary>
    public static float[] Render(Sfx id)
    {
        Rng rng = new Rng((uint)id + 101u);
        float[] d; float peak = 0.8f;
        switch (id)
        {
            case Sfx.UiMove:   // a soft wooden tok, quiet because it repeats
                d = Alloc(0.12f);
                Marimba(d, 0, Hz(88), 0.12f, 0.9f, 1.5f);
                Noise(d, rng, 0, 0.006f, 0.25f, Kind.High, 3500f, 3500f, 0.7f, 0.0003f, 600f);
                peak = 0.42f; break;
            case Sfx.UiSelect:   // two marimba notes up a fourth
                d = Alloc(0.42f);
                Marimba(d, 0, Hz(83), 0.4f, 0.8f); Glock(d, 0, Hz(95), 0.3f, 0.12f);
                Marimba(d, 0.07, Hz(88), 0.4f, 1f); Glock(d, 0.07, Hz(100), 0.3f, 0.16f);
                peak = 0.7f; break;
            case Sfx.UiBack:     // the same two notes the other way, softer
                d = Alloc(0.34f);
                Marimba(d, 0, Hz(86), 0.3f, 0.8f, 1.3f);
                Marimba(d, 0.065, Hz(79), 0.3f, 0.9f, 1.3f);
                peak = 0.55f; break;
            case Sfx.UiToggle:   // a rubbery blip
                d = Alloc(0.14f);
                SineGlide(d, 0, 900f, 440f, 0.12f, 1f, 30f, 0.001f, 55f);
                SineGlide(d, 0, 1800f, 880f, 0.05f, 0.18f, 60f, 0.001f, 55f);
                Noise(d, rng, 0, 0.004f, 0.3f, Kind.High, 4000f, 4000f, 0.7f, 0.0002f, 800f);
                peak = 0.55f; break;
            case Sfx.Pause:      // a soft downward sigh
                d = Alloc(0.55f);
                Marimba(d, 0, Hz(79), 0.5f, 0.7f, 0.9f); Marimba(d, 0.09, Hz(72), 0.5f, 0.8f, 0.9f);
                SineGlide(d, 0, 170f, 70f, 0.4f, 0.5f, 9f, 0.01f, 8f);
                Noise(d, rng, 0, 0.3f, 0.15f, Kind.Low, 3000f, 300f, 0.6f, 0.03f, 9f);
                peak = 0.6f; break;
            case Sfx.Honk:
                d = RenderHonk(0.45f); peak = 0.55f; break;
            case Sfx.Crash:
                d = RenderCrash(rng); peak = 0.92f; break;
            case Sfx.Bump:
                d = Alloc(0.3f);
                SineGlide(d, 0, 130f, 50f, 0.28f, 1f, 17f, 0.001f, 28f);
                Noise(d, rng, 0, 0.06f, 0.35f, Kind.Low, 900f, 300f, 0.7f, 0.001f, 55f);
                SineGlide(d, 0.045, 85f, 50f, 0.2f, 0.3f, 22f, 0.001f, 25f);
                SoftClip(d, 1.6f);
                peak = 0.8f; break;
            case Sfx.Land:
                d = Alloc(0.5f);
                SineGlide(d, 0, 105f, 38f, 0.45f, 1f, 11f, 0.001f, 22f);
                Noise(d, rng, 0, 0.18f, 0.5f, Kind.Low, 1100f, 220f, 0.7f, 0.001f, 24f);
                {   // the suspension boing
                    int n = (int)(0.4f * Rate); double ph = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)Rate;
                        float f = 230f + 60f * (float)Math.Sin(Tau * 11f * t) * (float)Math.Exp(-5f * t);
                        ph += Tau * f / Rate;
                        d[i + (int)(0.03f * Rate)] += (float)Math.Sin(ph) * AD(t, 0.004f, 11f) * 0.22f;
                    }
                }
                SoftClip(d, 1.5f);
                peak = 0.85f; break;
            case Sfx.Pickup:     // a bloop with a sparkle
                d = Alloc(0.34f);
                SineGlide(d, 0, 420f, 1250f, 0.16f, 0.9f, 20f, 0.003f, 30f);
                Marimba(d, 0.05, Hz(88), 0.28f, 0.5f); Glock(d, 0.05, Hz(100), 0.25f, 0.1f);
                peak = 0.62f; break;
            case Sfx.Place:      // wood on wood
                d = Alloc(0.2f);
                SineGlide(d, 0, 230f, 110f, 0.16f, 1f, 30f, 0.001f, 40f);
                Noise(d, rng, 0, 0.03f, 0.55f, Kind.Band, 1500f, 900f, 1.3f, 0.0004f, 90f);
                Marimba(d, 0, Hz(55), 0.12f, 0.35f, 2f);
                peak = 0.7f; break;
            case Sfx.Splat:      // a wet squelch and a blup
                d = Alloc(0.5f);
                Noise(d, rng, 0, 0.32f, 1f, Kind.Band, 1700f, 260f, 3.2f, 0.004f, 9f);
                SineGlide(d, 0, 330f, 110f, 0.28f, 0.7f, 12f, 0.003f, 14f);
                SineGlide(d, 0.1, 260f, 90f, 0.2f, 0.45f, 16f, 0.003f, 14f);
                peak = 0.75f; break;
            case Sfx.OvenDing:   // a service bell
                d = Alloc(1.8f);
                Bell(d, 0, 1568f, 1.7f, 0.85f);
                Noise(d, rng, 0, 0.004f, 0.2f, Kind.High, 5000f, 5000f, 0.7f, 0.0002f, 900f);
                Reverb(d, 0.22f);
                peak = 0.7f; break;
            case Sfx.Delivery:   // marimba run up, then a till-bell "ka-ching"
                d = Alloc(1.6f);
                float[] run = { 72f, 76f, 79f, 84f };
                for (int k = 0; k < run.Length; k++) { Marimba(d, k * 0.075, Hz(run[k]), 0.5f, 0.7f); Glock(d, k * 0.075, Hz(run[k] + 12), 0.4f, 0.12f); }
                Bell(d, 0.33, Hz(96), 1.1f, 0.5f); Bell(d, 0.33, Hz(103), 1.1f, 0.35f);
                for (int k = 0; k < 5; k++) Glock(d, 0.36 + k * 0.045, Hz(100 + (k * 5) % 9), 0.2f, 0.08f);
                Reverb(d, 0.2f);
                peak = 0.75f; break;
            case Sfx.Win: d = RenderWin(rng); peak = 0.85f; break;
            case Sfx.Fail: d = RenderFail(); peak = 0.8f; break;
            case Sfx.Tick:       // wood block
                d = Alloc(0.11f);
                SineGlide(d, 0, 1150f, 950f, 0.09f, 1f, 55f, 0.0005f, 80f);
                Noise(d, rng, 0, 0.02f, 0.6f, Kind.Band, 2300f, 2300f, 1.4f, 0.0003f, 160f);
                peak = 0.6f; break;
            case Sfx.Go:         // "ta-DAA": two horn stabs and a cymbal
                d = Alloc(1.0f);
                Horn(d, 0, Hz(67), 0.1f, 0.45f, 0.012f, 0.05f, 1f, 5f, 0f);
                foreach (float m in new[] { 72f, 76f, 79f }) Horn(d, 0.13, Hz(m), 0.45f, 0.4f, 0.015f, 0.2f, 1f, 5.5f, 0.003f);
                Cymbal(d, rng, 0.13, 0.7f, 0.18f, 0f);
                Glock(d, 0.13, Hz(103), 0.5f, 0.15f);
                Reverb(d, 0.15f);
                peak = 0.8f; break;
            case Sfx.Squeak:     // a rubber-toy "eep"
                d = Alloc(0.2f);
                {
                    int n = (int)(0.17f * Rate); double ph = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)Rate;
                        float f = (1050f + 900f * (float)(1 - Math.Exp(-t * 22f))) * (1f + 0.05f * (float)Math.Sin(Tau * 28f * t));
                        ph += Tau * f / Rate;
                        float v = (float)Math.Sin(ph) + 0.4f * (float)Math.Sin(2 * ph + 0.6) + 0.15f * (float)Math.Sin(3 * ph);
                        d[i] += v * AD(t, 0.004f, 14f);
                    }
                }
                peak = 0.5f; break;
            case Sfx.Boost: d = RenderBoost(rng); peak = 0.8f; break;
            default:
                d = Alloc(0.1f); SineGlide(d, 0, 440f, 440f, 0.1f, 1f, 30f); break;
        }
        Fade(d);
        Normalize(d, peak);
        return d;
    }

    private static float[] RenderHonk(float len)
    {
        float[] d = Alloc(len + 0.12f);
        // two-note truck horn: a minor third apart, a touch of pitch drop at the start, the second a bit lower
        float[] tones = { 349f, 440f };
        foreach (float f in tones)
        {
            int n = d.Length; float p1 = 0, p2 = 0; Biquad lp = new Biquad(), bp = new Biquad();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float fr = f * (1f + 0.05f * (float)Math.Exp(-t * 45f));
                float dt = fr / Rate;
                p1 = (p1 + dt * Cents(-4)) % 1f; p2 = (p2 + dt * Cents(5)) % 1f;
                if ((i & 7) == 0) { lp.Set(Kind.Low, 2600f, 0.8f); bp.Set(Kind.Peak, 1000f, 1.3f, 7f); }
                float v = bp.Process(lp.Process(SawBl(p1, dt) * 0.5f + SqBl(p2, dt) * 0.5f));
                float env = Math.Min(1f, t / 0.012f) * (t < len ? 1f : (float)Math.Exp(-(t - len) / 0.03f));
                d[i] += v * env * (1f + 0.04f * (float)Math.Sin(Tau * 24f * t));
            }
        }
        SoftClip(d, 1.8f);
        return d;
    }

    private static float[] RenderCrash(Rng rng)
    {
        float[] d = Alloc(1.2f);
        // 1: the body: noise through a closing low-pass
        {
            Biquad lp = new Biquad();
            for (int i = 0; i < (int)(0.7f * Rate); i++)
            {
                float t = i / (float)Rate;
                if ((i & 15) == 0) lp.Set(Kind.Low, 220f + 7500f * (float)Math.Exp(-t * 7f), 0.9f);
                d[i] += lp.Process(rng.Next()) * AD(t, 0.001f, 5.2f) * 1.2f;
            }
        }
        // 2: the thump
        SineGlide(d, 0, 110f, 36f, 0.5f, 1.1f, 7f, 0.001f, 20f);
        // 3: bent metal: inharmonic partials with their own decays
        Partials(d, 0.0, 380f, new[] { 1f, 2.32f, 3.97f, 5.61f, 7.43f }, new[] { 0.5f, 0.4f, 0.3f, 0.22f, 0.15f }, new[] { 9f, 11f, 14f, 18f, 24f }, 0.5f, 0.55f, 0.0008f);
        Partials(d, 0.05, 612f, new[] { 1f, 2.76f, 4.2f }, new[] { 0.4f, 0.3f, 0.2f }, new[] { 13f, 18f, 22f }, 0.4f, 0.35f, 0.0008f);
        // 4: glass and debris tinkling after the hit
        for (int k = 0; k < 14; k++)
        {
            double at = 0.08 + k * 0.045 + rng.Next01() * 0.03;
            Partials(d, at, 1800f + rng.Next01() * 3200f, new[] { 1f, 2.4f }, new[] { 1f, 0.4f }, new[] { 40f, 70f }, 0.12f, 0.16f * (1f - k / 18f), 0.0004f);
        }
        SoftClip(d, 1.7f);
        Reverb(d, 0.16f, 0.7f, 0.5f);
        return d;
    }

    private static float[] RenderWin(Rng rng)
    {
        float[] d = Alloc(2.6f);
        // a four-note fanfare, then a held major chord with a cymbal swell and glockenspiel sparkle
        Horn(d, 0.00, Hz(67), 0.12f, 0.5f, 0.012f, 0.05f);
        Horn(d, 0.15, Hz(72), 0.12f, 0.5f, 0.012f, 0.05f);
        Horn(d, 0.30, Hz(76), 0.12f, 0.5f, 0.012f, 0.05f);
        foreach (float m in new[] { 72f, 76f, 79f, 84f }) Horn(d, 0.46, Hz(m), 1.0f, m == 84f ? 0.45f : 0.38f, 0.03f, 0.5f, 1f, 5.5f, 0.004f);
        Tom(d, rng, 0.0, 0.6f, 150f); Tom(d, rng, 0.15, 0.5f, 170f); Tom(d, rng, 0.30, 0.5f, 190f); Kick(d, rng, 0.46, 0.8f);
        Cymbal(d, rng, 0.46, 1.6f, 0.22f, 0.0f);
        float[] spark = { 96f, 100f, 103f, 108f, 103f, 108f, 112f };
        for (int k = 0; k < spark.Length; k++) Glock(d, 0.58 + k * 0.09, Hz(spark[k]), 0.5f, 0.22f);
        Reverb(d, 0.28f);
        return d;
    }

    private static float[] RenderFail()
    {
        float[] d = Alloc(2.4f);
        // sad trombone: four descending notes, a wah on each, the last one slides down and wobbles
        float[] notes = { 58f, 57f, 56f, 55f };
        double[] at = { 0.0, 0.42, 0.84, 1.26 };
        for (int k = 0; k < 4; k++)
        {
            bool last = k == 3;
            Horn(d, at[k], Hz(notes[k]), last ? 0.95f : 0.34f, 0.5f, 0.05f, last ? 0.2f : 0.08f, 0.55f, last ? 5f : 4f, last ? 0.02f : 0.006f, last ? Hz(notes[k] - 2.2f) : 0f, 1.4f, 2.6f);
        }
        Reverb(d, 0.12f);
        return d;
    }

    private static float[] RenderBoost(Rng rng)
    {
        float[] d = Alloc(0.9f);
        int n = d.Length; double ph = 0; Biquad bp = new Biquad(), lp = new Biquad();
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate, u = t / 0.9f;
            if ((i & 15) == 0) { bp.Set(Kind.Band, 350f * (float)Math.Pow(12f, Math.Min(1f, u * 1.4f)), 1.1f); lp.Set(Kind.Low, 800f + 3500f * u, 0.7f); }
            float env = Math.Min(1f, t / 0.05f) * (float)Math.Exp(-Math.Max(0f, t - 0.2f) * 3.6f);
            ph += Tau * (110f + 520f * u * u) / Rate;
            float saw = (float)(ph / Tau % 1.0) * 2f - 1f;
            d[i] += (bp.Process(rng.Next()) * 1.4f + lp.Process(saw) * 0.5f) * env;
        }
        SineGlide(d, 0, 140f, 60f, 0.3f, 0.6f, 9f, 0.002f, 16f);
        Reverb(d, 0.12f);
        return d;
    }

    // ------------------------------------------------------------------------------------------------ engine
    /// <summary>A seamless 1 s idle at 40 firing pulses/s (pitch it with AudioSource.pitch): harmonics with an exhaust formant, cycle wobble and a rumble made of integer-Hz partials, so it loops exactly.</summary>
    public static float[] EngineLoop()
    {
        float[] d = new float[Rate];
        Rng rng = new Rng(77);
        const float f0 = 40f;
        float[] ph = new float[40];
        for (int h = 0; h < ph.Length; h++) ph[h] = rng.Next01() * (float)Tau;
        float[] wob = { rng.Next01() * 6f, rng.Next01() * 6f, rng.Next01() * 6f };
        for (int i = 0; i < d.Length; i++)
        {
            double t = i / (double)Rate;
            float v = 0f;
            // firing: a 4-stroke engine has strong sub-harmonics (half and a quarter of the firing rate) too
            for (int h = 1; h < 40; h++)
            {
                float amp = 1f / (float)Math.Pow(h, 0.95f);
                float formant = 1f + 1.6f * (float)Math.Exp(-Math.Pow((h * f0 - 260f) / 150f, 2.0)) + 0.8f * (float)Math.Exp(-Math.Pow((h * f0 - 620f) / 260f, 2.0));
                v += (float)Math.Sin(Tau * h * f0 * t + ph[h]) * amp * formant * 0.35f;
            }
            v += (float)Math.Sin(Tau * (f0 / 2) * t + 1.3) * 0.55f + (float)Math.Sin(Tau * (f0 / 4) * t + 0.4) * 0.35f;
            float am = 1f + 0.18f * (float)Math.Sin(Tau * 7 * t + wob[0]) + 0.1f * (float)Math.Sin(Tau * 13 * t + wob[1]) + 0.06f * (float)Math.Sin(Tau * 3 * t + wob[2]);
            d[i] = v * am;
        }
        // rumble / intake hiss: random-phase partials at integer Hz (periodic noise), low-weighted toward the bass
        for (int k = 0; k < 90; k++)
        {
            int hz = 20 + (int)(rng.Next01() * 700f);
            float amp = 0.05f * (float)Math.Exp(-hz / 380f);
            float p = rng.Next01() * (float)Tau;
            for (int i = 0; i < d.Length; i++) d[i] += (float)Math.Sin(Tau * hz * (i / (double)Rate) + p) * amp;
        }
        SoftClip(d, 1.4f);
        Normalize(d, 0.5f);
        return d;
    }

    // ------------------------------------------------------------------------------------------------ music
    private struct Track
    {
        public float[] Buf; public float Pan; public int Loop;
        // the buffer runs 4 s past the loop so ringing notes can be folded back onto the start
        public Track(int n, float pan) { Buf = new float[n + 4 * Rate]; Pan = pan; Loop = n; }
    }

    private static readonly Dictionary<string, int> NoteIx = new Dictionary<string, int>
        { { "C", 0 }, { "D", 2 }, { "E", 4 }, { "F", 5 }, { "G", 7 }, { "A", 9 }, { "B", 11 } };

    /// <summary>"A4", "G#5", "Bb3" to a MIDI note; "-" is a rest.</summary>
    private static int Midi(string n)
    {
        if (n == "-") return -1;
        int i = 1, acc = NoteIx[n.Substring(0, 1)];
        if (n[i] == '#') { acc++; i++; } else if (n[i] == 'b') { acc--; i++; }
        int oct = int.Parse(n.Substring(i));
        return 12 * (oct + 1) + acc;
    }

    /// <summary>Mixes the tracks to interleaved stereo with a seamless reverb (the loop is rendered three times and the middle copy kept).</summary>
    private static float[] MixLoop(Track[] tracks, float wet, float peak, float rms)
    {
        int n = tracks[0].Loop;
        foreach (Track tr in tracks) for (int i = n; i < tr.Buf.Length; i++) tr.Buf[i - n] += tr.Buf[i];
        float[] l = new float[n * 3], r = new float[n * 3];
        foreach (Track t in tracks)
        {
            float gl = (float)Math.Cos((t.Pan + 1f) * Math.PI / 4f), gr = (float)Math.Sin((t.Pan + 1f) * Math.PI / 4f);
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < n; i++) { l[c * n + i] += t.Buf[i] * gl; r[c * n + i] += t.Buf[i] * gr; }
        }
        Reverb(l, wet, 0.78f, 0.4f, 0);
        Reverb(r, wet, 0.78f, 0.4f, 23);
        float[] o = new float[n * 2];
        for (int i = 0; i < n; i++) { o[2 * i] = l[n + i]; o[2 * i + 1] = r[n + i]; }
        // level: scale to the RMS target, then limit
        double sum = 0; for (int i = 0; i < o.Length; i++) sum += o[i] * o[i];
        float cur = (float)Math.Sqrt(sum / o.Length);
        float g = cur > 1e-6f ? rms / cur : 1f;
        for (int i = 0; i < o.Length; i++) o[i] *= g;
        float m = 0f; for (int i = 0; i < o.Length; i++) m = Math.Max(m, Math.Abs(o[i]));
        if (m > peak) { float k = peak / m; for (int i = 0; i < o.Length; i++) o[i] *= k; }   // tame the loudest peaks only
        return o;
    }

    /// <summary>Tarantella in A minor, 6/8: oom-pah upright bass, strummed guitar offbeats, tremolo mandolin tune, hand drum and tambourine. 16 bars, 16 s.</summary>
    public static float[] DriveMusic()
    {
        const double E = 1.0 / 6.0;   // an eighth note: one bar of 6/8 = 1 s
        const int bars = 16;
        int n = (int)(bars * 6 * E * Rate);
        Rng rng = new Rng(5);
        Track bass = new Track(n, 0f), guitar = new Track(n, 0.35f), lead = new Track(n, -0.3f), perc = new Track(n, 0.05f), pad = new Track(n, 0f);

        string[] chordNames = { "Am", "E7", "Am", "E7", "Dm", "Am", "E7", "Am", "C", "G", "Am", "E7", "Dm", "Am", "E7", "Am" };
        var chords = new Dictionary<string, string[]>
        {
            { "Am", new[] { "A2", "E3", "A3", "C4", "E4" } }, { "E7", new[] { "E2", "B2", "E3", "G#3", "D4" } },
            { "Dm", new[] { "D2", "A2", "D3", "F3", "A3" } }, { "C", new[] { "C2", "G2", "C3", "E3", "G3" } }, { "G", new[] { "G2", "D3", "G3", "B3", "D4" } },
        };
        string[] melody =
        {
            "A4 C5 E5 A5 E5 C5", "B4 E5 G#5 B5 G#5 E5", "C5 E5 A5 C6 A5 E5", "D5 B4 G#4 E4 G#4 B4",
            "D5 F5 A5 D6 A5 F5", "C5 E5 A5 E5 C5 A4", "B4 G#4 B4 D5 B4 G#4", "A4 - - A4 - -",
            "E5 G5 C6 G5 E5 C5", "D5 G5 B5 G5 D5 B4", "C5 E5 A5 E5 C5 E5", "B4 E5 G#5 E5 B4 G#4",
            "F5 A5 D6 A5 F5 D5", "E5 A5 C6 A5 E5 C5", "B4 D5 E5 G#5 E5 D5", "A4 C5 E5 A5 - -",
        };

        for (int bar = 0; bar < bars; bar++)
        {
            string[] ch = chords[chordNames[bar]];
            double t0 = bar * 6 * E;
            bool second = bar >= 8;
            // oom-pah bass: root on 1, fifth on 4 (the walk gets busier in the second half)
            Pluck(bass.Buf, rng, t0 + Jit(rng), Hz(Midi(ch[0])), 0.5f, 0.85f, 0.18f, 0.9965f, 0.05f);
            Pluck(bass.Buf, rng, t0 + 3 * E + Jit(rng), Hz(Midi(ch[1])), 0.45f, 0.7f, 0.18f, 0.9965f, 0.05f);
            if (second && bar % 2 == 1) Pluck(bass.Buf, rng, t0 + 5 * E + Jit(rng), Hz(Midi(ch[0]) + 12), 0.3f, 0.35f, 0.2f, 0.996f, 0.05f);
            // guitar: short strums on the offbeats (eighths 2, 3, 5, 6)
            foreach (int step in new[] { 1, 2, 4, 5 })
                for (int s = 2; s < ch.Length; s++)
                    Pluck(guitar.Buf, rng, t0 + step * E + s * 0.006 + Jit(rng), Hz(Midi(ch[s])), 0.28f, step == 1 || step == 4 ? 0.22f : 0.15f, 0.55f, 0.992f, 0.08f);
            // reed chord swell in the second half
            if (second) foreach (int s in new[] { 2, 3, 4 }) Reed(pad.Buf, t0, Hz(Midi(ch[s]) + 12), 5.4f * (float)E, 0.075f, 0.12f, 0.25f);
            // percussion: kick on 1, hand drum on 4, brush and tambourine on the offbeats, shaker on each eighth
            Kick(perc.Buf, rng, t0, 0.5f); Tom(perc.Buf, rng, t0 + 3 * E, 0.3f);
            for (int k = 0; k < 6; k++) Shaker(perc.Buf, rng, t0 + k * E + Jit(rng), k % 3 == 0 ? 0.035f : 0.055f);
            Tambourine(perc.Buf, rng, t0 + 1 * E, 0.07f); Tambourine(perc.Buf, rng, t0 + 2 * E, 0.06f); Tambourine(perc.Buf, rng, t0 + 4 * E, 0.07f); Tambourine(perc.Buf, rng, t0 + 5 * E, 0.06f);
            if (bar % 4 == 3) Brush(perc.Buf, rng, t0 + 5 * E, 0.1f, 0.25f);
            // lead: tremolo-picked mandolin; each note is re-plucked every 50 ms with a gentle swell
            string[] notes = melody[bar].Split(' ');
            for (int k = 0; k < 6; k++)
            {
                int m = Midi(notes[k]);
                if (m < 0) continue;
                int span = 1;
                while (k + span < 6 && notes[k + span] == "-") span++;
                double len = span * E;
                for (double tt = 0; tt < len - 0.01; tt += 0.052)
                    Pluck(lead.Buf, rng, t0 + k * E + tt + Jit(rng) * 0.3, Hz(m) * (tt > 0 ? 1.0007f : 1f), 0.16f, (tt == 0 ? 0.34f : 0.2f) * (0.8f + 0.2f * rng.Next01()), 0.7f, 0.991f, 0.05f);
            }
        }
        return MixLoop(new[] { bass, guitar, lead, perc, pad }, 0.14f, 0.7f, 0.115f);
    }

    /// <summary>The menu bed: a slow waltz-like 6/8 in C, fingerpicked guitar, upright bass, a reed melody and brushes. 16 bars, 24 s.</summary>
    public static float[] MenuMusic()
    {
        const double E = 0.25;   // an eighth: one bar = 1.5 s
        const int bars = 16;
        int n = (int)(bars * 6 * E * Rate);
        Rng rng = new Rng(9);
        Track bass = new Track(n, -0.05f), guitar = new Track(n, 0.3f), lead = new Track(n, -0.25f), perc = new Track(n, 0.1f), pad = new Track(n, 0f), bells = new Track(n, 0.4f);

        string[] progression = { "Am", "F", "C", "E7", "Am", "Dm", "G7", "C", "Am", "F", "C", "G7", "F", "Dm", "G7", "C" };
        var voic = new Dictionary<string, string[]>
        {
            { "Am", new[] { "A2", "E3", "A3", "C4", "E4" } }, { "F", new[] { "F2", "C3", "F3", "A3", "C4" } }, { "C", new[] { "C3", "G3", "C4", "E4", "G4" } },
            { "E7", new[] { "E2", "B2", "E3", "G#3", "D4" } }, { "Dm", new[] { "D3", "A3", "D4", "F4", "A4" } }, { "G7", new[] { "G2", "D3", "F3", "B3", "D4" } },
        };
        // melody: (eighth index within the 2-bar phrase pair, note, length in eighths) per 2 bars
        string[][] tune =
        {
            new[] { "0 E5 3", "3 C5 3", "6 A4 3", "9 B4 3" },
            new[] { "0 C5 3", "3 A4 3", "6 F4 3", "9 A4 3" },
            new[] { "0 G4 3", "3 E5 3", "6 D5 3", "9 B4 3" },
            new[] { "0 C5 6", "6 E5 3", "9 G5 3" },
            new[] { "0 A5 3", "3 E5 3", "6 C5 3", "9 E5 3" },
            new[] { "0 F5 3", "3 D5 3", "6 A4 3", "9 D5 3" },
            new[] { "0 D5 3", "3 B4 3", "6 G4 3", "9 B4 3" },
            new[] { "0 C5 9", "9 - 3" },
        };

        for (int bar = 0; bar < bars; bar++)
        {
            string[] v = voic[progression[bar]];
            double t0 = bar * 6 * E;
            // upright bass on 1 and 4, a long soft note
            Pluck(bass.Buf, rng, t0 + Jit(rng), Hz(Midi(v[0])), 0.9f, 0.9f, 0.12f, 0.9985f, 0.03f);
            Pluck(bass.Buf, rng, t0 + 3 * E + Jit(rng), Hz(Midi(v[1])), 0.8f, 0.6f, 0.12f, 0.9985f, 0.03f);
            // fingerpicked arpeggio: 1-3-4-5-4-3 over the chord, like a gentle lullaby
            int[] pattern = { 2, 3, 4, 3, 4, 3 };
            for (int k = 0; k < 6; k++)
                Pluck(guitar.Buf, rng, t0 + k * E + Jit(rng), Hz(Midi(v[pattern[k]])), 0.9f, k == 0 ? 0.3f : 0.2f, 0.4f, 0.9965f, 0.05f);
            // a held reed chord, quiet, every second bar
            if (bar % 2 == 0)
                foreach (int s in new[] { 2, 3, 4 }) Reed(pad.Buf, t0, Hz(Midi(v[s])), 11f * (float)E, 0.06f, 0.5f, 0.6f, 4.4f);
            // brushes: soft sweep on 1, a tap on 4
            Brush(perc.Buf, rng, t0, 0.06f, 0.4f); Brush(perc.Buf, rng, t0 + 3 * E, 0.045f, 0.3f);
            Shaker(perc.Buf, rng, t0 + 1.5 * E, 0.02f); Shaker(perc.Buf, rng, t0 + 4.5 * E, 0.02f);
            if (bar % 2 == 0)
            {
                // melody (two bars at a time) on the reed
                foreach (string ev in tune[bar / 2])
                {
                    string[] p = ev.Split(' ');
                    int m = Midi(p[1]); if (m < 0) continue;
                    double at = t0 + int.Parse(p[0]) * E;
                    float len = int.Parse(p[2]) * (float)E;
                    Reed(lead.Buf, at, Hz(m), len * 0.93f, 0.16f, 0.08f, 0.35f, 5.3f);
                    Glock(bells.Buf, at + 0.0, Hz(m + 12), 0.6f, 0.025f);
                }
            }
        }
        return MixLoop(new[] { bass, guitar, lead, perc, pad, bells }, 0.26f, 0.7f, 0.1f);
    }

    /// <summary>One plucked string at <paramref name="freq"/> Hz (for the AudioLab tuning check).</summary>
    public static float[] PluckTest(float freq)
    {
        float[] d = Alloc(1f);
        Pluck(d, new Rng(3), 0, freq, 1f, 1f, 0.6f, 0.996f);
        return d;
    }

    private static double Jit(Rng rng) => rng.Next01() * 0.006;   // humanising: always late, never before the bar line
}
