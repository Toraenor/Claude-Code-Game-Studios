using UnityEngine;

/// <summary>
/// A thing lying on the road. Implements story-002 (design/game-brief.md, MVP feature 4),
/// ported from generate() and roadCollisions() in prototypes/pizza-rush-2/index.html.
/// The world (the route or the city, story 007) places instances of hazard prefabs and calls
/// <see cref="Interact"/> once per truck fixed step while the truck is within reach.
/// A hazard lies at a world position on a road running in a direction; "along" and "across" below are
/// measured from its origin in that frame.
/// </summary>
public abstract class Hazard : MonoBehaviour
{
    private Vector2 _origin;
    private Vector2 _direction = Vector2.up;

    /// <summary>World position (x, z) where the hazard was placed.</summary>
    public Vector2 Origin => _origin;

    /// <summary>Half the width of the road the hazard spans, in metres (full-width hazards stretch to it).</summary>
    public float HalfWidth { get; private set; }

    private void OnEnable() => RushMeter.Register(this);

    private void OnDisable() => RushMeter.Unregister(this);

    /// <summary>Puts the hazard on the road and resets any state left from an earlier use.</summary>
    /// <param name="world">What it lies in.</param>
    /// <param name="position">World position (x, z) in metres.</param>
    /// <param name="direction">The way the road runs there; any length, not zero.</param>
    /// <param name="yaw">Extra turn about the vertical in radians.</param>
    /// <param name="halfWidth">Half the road width in metres.</param>
    public void Place(IDriveWorld world, Vector2 position, Vector2 direction, float yaw, float halfWidth)
    {
        _origin = position;
        _direction = direction.normalized;
        HalfWidth = halfWidth;
        transform.position = new Vector3(position.x, 0f, position.y);
        transform.rotation = Quaternion.Euler(0f, (Mathf.Atan2(_direction.x, _direction.y) + yaw) * Mathf.Rad2Deg, 0f);
        OnPlaced(world);
    }

    /// <summary>Called by <see cref="Place"/> after the hazard is positioned.</summary>
    protected virtual void OnPlaced(IDriveWorld world) { }

    /// <summary>Called every truck fixed step while the hazard is alive (for motion of its own).</summary>
    public virtual void Tick(IDriveWorld world, float dt) { }

    /// <summary>Called every truck fixed step while the truck is near and low enough to touch it.</summary>
    public abstract void Interact(IDriveWorld world, TruckController truck, float dt);

    /// <summary>Distance of a world point from the origin along the road direction.</summary>
    protected float Along(Vector2 point) => Vector2.Dot(point - _origin, _direction);

    /// <summary>Distance of a world point from the origin to the right of the road direction.</summary>
    protected float Across(Vector2 point) => Vector2.Dot(point - _origin, Right);

    /// <summary>Unit vector to the right of the road direction.</summary>
    protected Vector2 Right => new Vector2(_direction.y, -_direction.x);

    /// <summary>The road direction, unit length.</summary>
    protected Vector2 Direction => _direction;
}
