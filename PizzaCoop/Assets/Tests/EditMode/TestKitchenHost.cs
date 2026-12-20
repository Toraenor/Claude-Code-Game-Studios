using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A kitchen as a machine sees it (story 020), for testing a machine without a scene: it records what lies about, what
/// was lost out of the window and what was said. Destroy it after the test.
/// </summary>
public class TestKitchenHost : IKitchenHost
{
    /// <summary>What lies about.</summary>
    public readonly List<LooseItem> LooseItems = new List<LooseItem>();
    /// <summary>What went out of the window.</summary>
    public readonly List<KitchenItem> Lost = new List<KitchenItem>();
    /// <summary>Messages, in order.</summary>
    public readonly List<string> Messages = new List<string>();

    /// <inheritdoc/>
    public KitchenTuning Tuning { get; } = ScriptableObject.CreateInstance<KitchenTuning>();
    /// <inheritdoc/>
    public KitchenPhysicsTuning PhysicsTuning { get; } = ScriptableObject.CreateInstance<KitchenPhysicsTuning>();
    /// <inheritdoc/>
    public KitchenItem Held { get; set; }
    /// <inheritdoc/>
    public IReadOnlyList<LooseItem> Loose => LooseItems;

    /// <inheritdoc/>
    public void PutInHands(KitchenItem item) => Held = item;

    /// <inheritdoc/>
    public KitchenItem TakeFromHands()
    {
        KitchenItem item = Held;
        Held = null;
        return item;
    }

    /// <inheritdoc/>
    public void AddLoose(LooseItem item) => LooseItems.Add(item);
    /// <inheritdoc/>
    public void Say(string text, bool good) => Messages.Add(text);
    /// <inheritdoc/>
    public void Lose(KitchenItem item, Vector3 from) => Lost.Add(item);

    /// <summary>Destroys the tuning assets made for the test.</summary>
    public void Destroy()
    {
        Object.DestroyImmediate(Tuning);
        Object.DestroyImmediate(PhysicsTuning);
    }
}
