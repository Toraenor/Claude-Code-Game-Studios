using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

/// <summary>
/// AudioLab: renders the game's synthesised sounds offline so they can be inspected without ears.
/// Usage: dotnet run --project tools/audio/AudioLab -- &lt;outDir&gt; [name ...]
/// Writes a 16-bit WAV and a PNG (waveform on top, log-frequency spectrogram below) per sound, and prints level stats
/// (peak, RMS, duration, spectral centroid, longest silence at the loop seam).
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "out";
        Directory.CreateDirectory(dir);
        HashSet<string> only = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i < args.Length; i++) only.Add(args[i]);
        if (args.Length > 1 && args[1] == "tune")
        {
            foreach (float f in new[] { 55f, 110f, 220f, 440f, 880f, 1319f })
            {
                float[] p = SfxSynth.PluckTest(f);
                int lo = (int)(SfxSynth.Rate / (f * 1.1f)), hi = (int)(SfxSynth.Rate / (f * 0.9f)), best = lo; double bv = -1;
                for (int lag = lo; lag <= hi; lag++) { double c = 0; for (int i = 2000; i < 12000; i++) c += p[i] * p[i + lag]; if (c > bv) { bv = c; best = lag; } }
                Console.WriteLine("pluck {0} Hz -> measured {1:F1} Hz ({2:F1} cents)", f, SfxSynth.Rate / (double)best, 1200 * Math.Log(SfxSynth.Rate / (double)best / f, 2));
            }
            return;
        }
        Console.WriteLine("{0,-12} {1,6} {2,6} {3,7} {4,8} {5}", "sound", "sec", "peak", "rms_dB", "centroid", "notes");
        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
            if (only.Count == 0 || only.Contains(id.ToString())) Report(dir, id.ToString(), SfxSynth.Render(id), 1);
        if (only.Count == 0 || only.Contains("EngineLoop")) Report(dir, "EngineLoop", SfxSynth.EngineLoop(), 1);
        if (only.Count == 0 || only.Contains("DriveMusic")) Report(dir, "DriveMusic", SfxSynth.DriveMusic(), 2);
        if (only.Count == 0 || only.Contains("MenuMusic")) Report(dir, "MenuMusic", SfxSynth.MenuMusic(), 2);
    }

    private static void Report(string dir, string name, float[] data, int channels)
    {
        int frames = data.Length / channels;
        float[] mono = new float[frames];
        for (int i = 0; i < frames; i++) { float s = 0; for (int c = 0; c < channels; c++) s += data[i * channels + c]; mono[i] = s / channels; }
        float peak = 0; double sum = 0;
        foreach (float v in data) { peak = Math.Max(peak, Math.Abs(v)); sum += v * v; }
        double rms = Math.Sqrt(sum / data.Length);
        bool bad = false; foreach (float v in data) if (float.IsNaN(v) || float.IsInfinity(v)) bad = true;
        // seam: jump between the last and first frame (a click when looped)
        float seam = Math.Abs(mono[frames - 1] - mono[0]);
        double[] spec = Spectrogram(mono, out int cols, out int rows, out double centroid);
        WriteWav(Path.Combine(dir, name + ".wav"), data, channels);
        WritePng(Path.Combine(dir, name + ".png"), mono, spec, cols, rows);
        Console.WriteLine("{0,-12} {1,6:F2} {2,6:F2} {3,7:F1} {4,8:F0} {5}", name, frames / (double)SfxSynth.Rate, peak, 20 * Math.Log10(rms + 1e-9), centroid, (bad ? "NaN! " : "") + (seam > 0.1f ? "seam=" + seam.ToString("F2") : ""));
    }

    private static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len, wr = Math.Cos(ang), wi = Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = i + k + len / 2;
                    double xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi;
                    double nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                }
            }
        }
    }

    // magnitude (dB) on a log-frequency axis: rows = 160 bins from 50 Hz to 16 kHz
    private static double[] Spectrogram(float[] x, out int cols, out int rows, out double centroid)
    {
        const int N = 2048;
        int hop = Math.Max(256, x.Length / 900);
        cols = Math.Max(1, (x.Length - N) / hop + 1);
        rows = 160;
        double[] outv = new double[cols * rows];
        double[] re = new double[N], im = new double[N];
        double cNum = 0, cDen = 0;
        for (int c = 0; c < cols; c++)
        {
            for (int i = 0; i < N; i++) { int k = c * hop + i; re[i] = k < x.Length ? x[k] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N)) : 0; im[i] = 0; }
            Fft(re, im);
            for (int r = 0; r < rows; r++)
            {
                double f0 = 50 * Math.Pow(16000.0 / 50, r / (double)rows), f1 = 50 * Math.Pow(16000.0 / 50, (r + 1) / (double)rows);
                int b0 = (int)(f0 * N / SfxSynth.Rate), b1 = Math.Max(b0 + 1, (int)(f1 * N / SfxSynth.Rate));
                double m = 0;
                for (int b = b0; b < b1 && b < N / 2; b++) m = Math.Max(m, Math.Sqrt(re[b] * re[b] + im[b] * im[b]));
                outv[c * rows + r] = 20 * Math.Log10(m / N + 1e-7);
                double e = m * m; cNum += e * (f0 + f1) / 2; cDen += e;
            }
        }
        centroid = cDen > 0 ? cNum / cDen : 0;
        return outv;
    }

    private static void WriteWav(string path, float[] data, int channels)
    {
        using (BinaryWriter w = new BinaryWriter(File.Create(path)))
        {
            int bytes = data.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(SfxSynth.Rate); w.Write(SfxSynth.Rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (float v in data) w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32767));
        }
    }

    // ---- PNG (RGB, stored with zlib) ----
    private static void WritePng(string path, float[] mono, double[] spec, int cols, int rows)
    {
        int W = 900, wavH = 110, specH = 320, H = wavH + specH;
        byte[] px = new byte[W * H * 3];
        for (int i = 0; i < px.Length; i += 3) { px[i] = 18; px[i + 1] = 16; px[i + 2] = 28; }
        // waveform: min/max per column
        for (int x = 0; x < W; x++)
        {
            int a = (int)((long)x * mono.Length / W), b = Math.Max(a + 1, (int)((long)(x + 1) * mono.Length / W));
            float lo = 0, hi = 0;
            for (int i = a; i < b && i < mono.Length; i++) { lo = Math.Min(lo, mono[i]); hi = Math.Max(hi, mono[i]); }
            int y0 = (int)(wavH / 2 - hi * (wavH / 2 - 3)), y1 = (int)(wavH / 2 - lo * (wavH / 2 - 3));
            for (int y = Math.Max(0, y0); y <= Math.Min(wavH - 1, y1); y++) Set(px, W, x, y, 120, 220, 160);
            Set(px, W, x, wavH / 2, 60, 60, 80);
        }
        for (int x = 0; x < W; x++)
        {
            int c = Math.Min(cols - 1, (int)((long)x * cols / W));
            for (int y = 0; y < specH; y++)
            {
                int r = rows - 1 - (int)((long)y * rows / specH);
                double db = spec[c * rows + r];
                double v = Math.Max(0, Math.Min(1, (db + 95) / 70.0));
                byte rr = (byte)(255 * Math.Min(1, v * 1.6)), gg = (byte)(255 * Math.Max(0, Math.Min(1, v * 1.6 - 0.5))), bb = (byte)(255 * Math.Max(0, 0.5 - Math.Abs(v - 0.35)) * 1.2);
                Set(px, W, x, wavH + y, rr, gg, bb);
            }
        }
        // frequency gridlines: 100, 1k, 10k
        foreach (double f in new[] { 100.0, 500.0, 1000.0, 5000.0, 10000.0 })
        {
            int y = wavH + specH - 1 - (int)(Math.Log(f / 50) / Math.Log(16000.0 / 50) * specH);
            for (int x = 0; x < W; x += 3) Set(px, W, x, y, 90, 90, 130);
        }
        byte[] raw = new byte[(W * 3 + 1) * H];
        for (int y = 0; y < H; y++) { raw[y * (W * 3 + 1)] = 0; Buffer.BlockCopy(px, y * W * 3, raw, y * (W * 3 + 1) + 1, W * 3); }
        using (MemoryStream ms = new MemoryStream())
        {
            using (ZLibStream z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length);
            byte[] idat = ms.ToArray();
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                Chunk(w, "IHDR", Concat(BE(W), BE(H), new byte[] { 8, 2, 0, 0, 0 }));
                Chunk(w, "IDAT", idat);
                Chunk(w, "IEND", new byte[0]);
            }
        }
    }

    private static void Set(byte[] px, int W, int x, int y, byte r, byte g, byte b) { int i = (y * W + x) * 3; px[i] = r; px[i + 1] = g; px[i + 2] = b; }
    private static byte[] BE(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    private static byte[] Concat(params byte[][] a) { var l = new List<byte>(); foreach (var x in a) l.AddRange(x); return l.ToArray(); }
    private static void Chunk(BinaryWriter w, string type, byte[] data)
    {
        w.Write(BE(data.Length));
        byte[] t = Encoding.ASCII.GetBytes(type);
        w.Write(t); w.Write(data);
        uint crc = 0xFFFFFFFF;
        foreach (byte b in Concat(t, data)) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1; }
        w.Write(BE((int)~crc));
    }
}
