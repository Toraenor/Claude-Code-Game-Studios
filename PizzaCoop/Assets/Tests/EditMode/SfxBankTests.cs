using System;
using NUnit.Framework;
using UnityEngine;

/// <summary>Every synthesised clip exists, has sound, and stays in range (no NaN, no clipping past 1).</summary>
public class SfxBankTests
{
    [Test]
    public void EverySfx_HasAFiniteInRangeClipWithSound()
    {
        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
        {
            AudioClip clip = SfxBank.Get(id);
            Assert.IsNotNull(clip, id.ToString());
            AssertClip(clip, id.ToString());
        }
    }

    [Test]
    public void MusicAndEngine_AreLoopsWithSound()
    {
        AssertClip(SfxBank.MenuMusic, "menu music");
        AssertClip(SfxBank.DriveMusic, "drive music");
        AssertClip(SfxBank.EngineLoop, "engine");
        Assert.Greater(SfxBank.MenuMusic.length, 8f);
    }

    [Test]
    public void Get_ReturnsTheSameClipTwice()
    {
        Assert.AreSame(SfxBank.Get(Sfx.Honk), SfxBank.Get(Sfx.Honk));
    }

    private static void AssertClip(AudioClip clip, string label)
    {
        float[] data = new float[clip.samples * clip.channels];
        Assert.IsTrue(clip.GetData(data, 0), label + ": data readable");
        float peak = 0f;
        foreach (float v in data)
        {
            Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), label + ": NaN or infinity");
            peak = Mathf.Max(peak, Mathf.Abs(v));
        }
        Assert.Greater(peak, 0.05f, label + ": silent");
        Assert.LessOrEqual(peak, 1.001f, label + ": clips");
    }
}
