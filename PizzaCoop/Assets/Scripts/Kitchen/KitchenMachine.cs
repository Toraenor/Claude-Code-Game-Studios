using System.Collections.Generic;
using UnityEngine;

/// <summary>What the kitchen feels in one fixed step: the truck's push, as <see cref="KitchenPhysics"/> computes it (story 020).</summary>
public readonly struct KitchenPush
{
    /// <summary>The change of velocity given to everything in the kitchen this step (kitchen-local m/s): the truck's, reversed and scaled by the inertia.</summary>
    public readonly Vector3 Velocity;
    /// <summary>Its horizontal strength (m/s^2), what a surface's grip is compared with.</summary>
    public readonly float Horizontal;
    /// <summary>Length of the step (s).</summary>
    public readonly float Dt;

    /// <summary>A push of this velocity change and horizontal strength over a step of <paramref name="dt"/> seconds.</summary>
    public KitchenPush(Vector3 velocity, float horizontal, float dt)
    {
        Velocity = velocity;
        Horizontal = horizontal;
        Dt = dt;
    }
}

/// <summary>
/// The kitchen as a machine sees it: the cook's hands, what lies about, the tuning and the messages. The
/// <see cref="Kitchen"/> is the one in the game; tests give a machine their own.
/// </summary>
public interface IKitchenHost
{
    /// <summary>The kitchen's tuning (bake and burn times, reach).</summary>
    KitchenTuning Tuning { get; }
    /// <summary>The tuning of the kitchen's physics (how things are thrown in a hit).</summary>
    KitchenPhysicsTuning PhysicsTuning { get; }
    /// <summary>What the cook is carrying, or null.</summary>
    KitchenItem Held { get; }
    /// <summary>Puts an item in the cook's empty hands.</summary>
    void PutInHands(KitchenItem item);
    /// <summary>Takes what the cook carries out of their hands and returns it.</summary>
    KitchenItem TakeFromHands();
    /// <summary>Everything lying about: on the counter, on the floor, sliding or flying.</summary>
    IReadOnlyList<LooseItem> Loose { get; }
    /// <summary>Adds an item lying about (or flying), which the kitchen's physics then moves.</summary>
    void AddLoose(LooseItem item);
    /// <summary>A short message for the players, and whether it is good news.</summary>
    void Say(string text, bool good);
    /// <summary>Sends an item the machine no longer holds out of the back window for good (story 033), from where it was (kitchen-local).</summary>
    void Lose(KitchenItem item, Vector3 from);
}

/// <summary>
/// A machine of the kitchen: the oven, the cutting board, the grill to come. One contract, and the kitchen does not
/// know the types behind it: what the machine offers the cook right now (<see cref="Offer"/>), what it does as time
/// passes (<see cref="Tick"/>), what it holds (<see cref="Holding"/>), and how it reacts to the truck's push: every
/// step (<see cref="Feel"/>) and in an obstacle or a crash (<see cref="Knockable"/>, <see cref="KnockOne"/>).
/// A machine stands on the <see cref="KitchenStation"/> of its GameObject, in the kitchen's layout, which gives
/// its footprint and height. Implements story-020 (design/game-brief.md; plan in design/expansion/expansion-directions.md).
/// The rule that protects the game: every machine decides what a bump, a turn and a brake do to it.
/// </summary>
[RequireComponent(typeof(KitchenStation))]
public abstract class KitchenMachine : MonoBehaviour
{
    private KitchenStation _station;

    /// <summary>The kitchen this machine belongs to, set by <see cref="Attach"/>.</summary>
    protected IKitchenHost Host { get; private set; }

    /// <summary>The station the machine stands on: its footprint and height.</summary>
    public KitchenStation Station => _station != null ? _station : _station = GetComponent<KitchenStation>();

    /// <summary>Joins the machine to its kitchen. The kitchen calls it once, before anything else.</summary>
    public void Attach(IKitchenHost host)
    {
        Host = host;
        OnAttached();
    }

    /// <summary>
    /// True when the machine's own references are set. The kitchen leaves out a machine that is not valid, whatever the
    /// order of the Awake calls; the machine logs what is missing itself.
    /// </summary>
    public virtual bool Valid() => true;

    /// <summary>Called once the machine has its kitchen.</summary>
    protected virtual void OnAttached() { }

    /// <summary>
    /// What the act button does here for a cook carrying <paramref name="held"/> (null for empty hands): an action, a
    /// hint (an action with no run), or null when the machine has nothing to do with it. Asked every frame: no side effects.
    /// </summary>
    public abstract KitchenAction? Offer(KitchenItem held);

    /// <summary>Time passes (seconds of the frame).</summary>
    public virtual void Tick(float dt) { }

    /// <summary>Ingredients this machine makes from others (sliced mushrooms from mushrooms), so a layout knows what it can supply.</summary>
    public virtual IEnumerable<IngredientDefinition> Makes => System.Array.Empty<IngredientDefinition>();

    /// <summary>The item the machine holds, or null.</summary>
    public abstract KitchenItem Holding { get; }

    /// <summary>Where the held item is drawn, kitchen-local: by default on the middle of the station's top.</summary>
    public virtual Vector3 HoldPoint
    {
        get
        {
            Vector3 c = Station.KitchenPosition;
            return new Vector3(c.x, Station.Height, c.z);
        }
    }

    /// <summary>The truck's push in one fixed step: steering, drifting and braking.</summary>
    public virtual void Feel(in KitchenPush push) { }

    /// <summary>How many things an obstacle or a crash can knock off this machine right now.</summary>
    public virtual int Knockable => 0;

    /// <summary>An obstacle or a crash knocks one thing off. <paramref name="random"/> is the kitchen physics' own draw, so runs repeat.</summary>
    public virtual void KnockOne(Vector3 push, System.Random random) { }

    /// <summary>A random number between -span/2 and span/2.</summary>
    protected static float Centred(System.Random random, float span) => ((float)random.NextDouble() - 0.5f) * span;
}
