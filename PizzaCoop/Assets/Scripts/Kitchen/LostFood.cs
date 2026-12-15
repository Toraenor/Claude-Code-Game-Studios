using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Food that is gone for good: it flies from where it was through the truck's open back window, then tumbles on the
/// road behind the truck where the driver sees it. Only a show: it touches nothing and cannot be picked up.
/// Plain C#; <see cref="KitchenPhysics"/> owns it and the <see cref="Kitchen"/> draws the pieces.
/// Implements story-033 (design/expansion/expansion-directions.md).
/// </summary>
public class LostFood
{
    /// <summary>One flying item. Position and rotation are kitchen-local, so the kitchen can draw it like any other item.</summary>
    public class Piece
    {
        /// <summary>What was lost.</summary>
        public KitchenItem Item { get; internal set; }
        /// <summary>Where it is now, in kitchen-local metres.</summary>
        public Vector3 Position { get; internal set; }
        /// <summary>How it is turned, relative to the kitchen.</summary>
        public Quaternion Rotation { get; internal set; } = Quaternion.identity;
        /// <summary>Size, 1 inside the truck.</summary>
        public float Scale { get; internal set; } = 1f;
        /// <summary>True once it has left through the window.</summary>
        public bool Outside { get; internal set; }

        internal Vector3 From, To, WorldPosition, Velocity;
        internal Quaternion WorldRotation;
        internal float Time;
        internal bool Landed;
    }

    private const float RoadClearance = 0.12f;   // m, a piece lies this high so it does not sink into the road

    private readonly KitchenPhysicsTuning _tuning;
    private readonly System.Random _random;
    private readonly List<Piece> _pieces = new List<Piece>();

    /// <summary>Creates the show with its tuning and chance.</summary>
    public LostFood(KitchenPhysicsTuning tuning, System.Random random)
    {
        _tuning = tuning;
        _random = random;
    }

    /// <summary>Everything in flight or on the road now, oldest first.</summary>
    public IReadOnlyList<Piece> Pieces => _pieces;

    /// <summary>Sends an item out of the window from a kitchen-local position. The caller has already taken it out of the kitchen.</summary>
    public void Send(KitchenItem item, Vector3 from)
    {
        if (_pieces.Count >= _tuning.lostMax) _pieces.RemoveAt(0);
        // Aim at the middle part of the opening, so it clears the frame
        Vector2 room = _tuning.windowHalfSize * 0.6f;
        _pieces.Add(new Piece
        {
            Item = item, From = from, Position = from,
            To = _tuning.windowCentre + new Vector3(Centred() * room.x, Centred() * room.y, 0f),
        });
    }

    /// <summary>Moves every piece. <paramref name="truckVelocity"/> is the truck's world velocity; returns how many hit the road just now.</summary>
    public int Tick(float dt, Transform kitchen, Vector3 truckVelocity, float spin)
    {
        KitchenPhysicsTuning t = _tuning;
        int landed = 0;
        for (int i = _pieces.Count - 1; i >= 0; i--)
        {
            Piece p = _pieces[i];
            p.Time += dt;
            Quaternion turn = Quaternion.Euler(600f * spin * dt, 0f, 350f * spin * dt);
            if (!p.Outside)
            {
                float share = Mathf.Clamp01(p.Time / t.exitSeconds);
                // Over the cook's work and straight out: level with the window well before reaching it
                Vector3 bend = new Vector3(p.To.x, p.To.y, Mathf.Lerp(p.From.z, p.To.z, 0.5f));
                p.Position = Vector3.Lerp(Vector3.Lerp(p.From, bend, share), Vector3.Lerp(bend, p.To, share), share);
                p.Rotation *= turn;
                if (share < 1f) continue;
                p.Outside = true;
                p.Time = 0f;
                p.WorldPosition = kitchen.TransformPoint(p.Position);
                p.WorldRotation = kitchen.rotation * p.Rotation;
                p.Velocity = truckVelocity * t.exitKeepSpeed - kitchen.forward * t.exitSpeed.x + Vector3.up * t.exitSpeed.y + kitchen.right * (Centred() * t.exitScatter);
                continue;
            }
            if (p.Time > t.roadSeconds)
            {
                _pieces.RemoveAt(i);
                continue;
            }
            p.Scale = Mathf.Lerp(1f, t.exitScale, p.Time / 0.25f);
            p.Velocity += Vector3.down * (12f * dt);
            p.WorldPosition += p.Velocity * dt;
            if (p.WorldPosition.y < RoadClearance && p.Velocity.y < 0f)
            {
                p.WorldPosition.y = RoadClearance;
                p.Velocity = new Vector3(p.Velocity.x * 0.8f, -p.Velocity.y * 0.45f, p.Velocity.z * 0.8f);
                if (!p.Landed) landed++;
                p.Landed = true;
            }
            p.WorldRotation *= turn;
            p.Position = kitchen.InverseTransformPoint(p.WorldPosition);
            p.Rotation = Quaternion.Inverse(kitchen.rotation) * p.WorldRotation;
        }
        return landed;
    }

    private float Centred() => (float)_random.NextDouble() * 2f - 1f;
}
