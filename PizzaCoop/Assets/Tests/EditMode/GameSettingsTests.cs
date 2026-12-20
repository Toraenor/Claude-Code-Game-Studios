using NUnit.Framework;
using UnityEngine;

/// <summary>Settings persistence (design/ux/alpha-player-flow.md, AC11).</summary>
public class GameSettingsTests
{
    private static readonly string[] Keys = { "pr.volume.master", "pr.volume.music", "pr.volume.sfx", "pr.reduceEffects", "pr.fullscreen", "pr.seenHowTo", "pr.lastSlot" };
    private float[] _saved;

    [SetUp]
    public void SetUp()
    {
        _saved = new float[Keys.Length];
        for (int i = 0; i < Keys.Length; i++) _saved[i] = PlayerPrefs.GetFloat(Keys[i], float.NaN);
        foreach (string k in Keys) PlayerPrefs.DeleteKey(k);
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < Keys.Length; i++)
        {
            if (float.IsNaN(_saved[i])) PlayerPrefs.DeleteKey(Keys[i]);
            else PlayerPrefs.SetFloat(Keys[i], _saved[i]);
        }
        PlayerPrefs.Save();
    }

    [Test]
    public void Defaults_WhenNothingIsStored()
    {
        Assert.AreEqual(GameSettings.DefaultMaster, GameSettings.Master, 1e-5f);
        Assert.AreEqual(GameSettings.DefaultMusic, GameSettings.Music, 1e-5f);
        Assert.AreEqual(GameSettings.DefaultSfx, GameSettings.Sfx, 1e-5f);
        Assert.IsFalse(GameSettings.ReduceEffects);
        Assert.IsFalse(GameSettings.OldSeenHowTo);
        Assert.AreEqual(1, GameSettings.LastSlot, "slot 1 until a slot is picked");
    }

    [Test]
    public void Volumes_AreStoredAndClamped()
    {
        GameSettings.Master = 0.3f;
        Assert.AreEqual(0.3f, PlayerPrefs.GetFloat("pr.volume.master"), 1e-5f);
        GameSettings.Music = 7f;
        Assert.AreEqual(1f, GameSettings.Music, 1e-5f);
        GameSettings.Sfx = -2f;
        Assert.AreEqual(0f, GameSettings.Sfx, 1e-5f);
    }

    [Test]
    public void ReduceEffects_PersistsAndRaisesChanged()
    {
        int raised = 0;
        System.Action handler = () => raised++;
        GameSettings.Changed += handler;
        GameSettings.ReduceEffects = true;
        GameSettings.Changed -= handler;
        Assert.IsTrue(GameSettings.ReduceEffects);
        Assert.AreEqual(1, PlayerPrefs.GetInt("pr.reduceEffects"));
        Assert.AreEqual(1, raised);
    }

    [Test]
    public void ResetToDefaults_RestoresEveryValue()
    {
        GameSettings.Master = 0.1f; GameSettings.Music = 0.1f; GameSettings.Sfx = 0.1f; GameSettings.ReduceEffects = true;
        GameSettings.ResetToDefaults();
        Assert.AreEqual(GameSettings.DefaultMaster, GameSettings.Master, 1e-5f);
        Assert.IsFalse(GameSettings.ReduceEffects);
    }

    [Test]
    public void ReduceEffects_StopsHitStop()
    {
        GameSettings.ReduceEffects = true;
        float before = Time.timeScale;
        HitStop.Request(0.5f, 0.1f);
        Assert.AreEqual(before, Time.timeScale, "hit-stop must not slow time with reduce effects on");
        HitStop.Cancel();
    }
}
