using UnityEngine;

/// <summary>
/// A thing lying on the road. Implements story-002 (design/game-brief.md, MVP feature 4),
/// ported from generate() and roadCollisions() in prototypes/pizza-rush-2/index.html.
/// The route places pooled instances of hazard prefabs near the truck and calls
/// <see cref="Interact"/> once per truck fixed step while the truck is within reach.
/// </summary>
public abstract class Hazard : MonoBehaviour
{
    /// <summary>Distance along the route (world z) of the hazard's origin, in metres.</summary>
    public float S { get; private set; }

    /// <summary>Sideways offset from the road centre in metres.</summary>
    public float Lateral { get; private set; }

    /// <summary>Puts the hazard on the road and resets any state left from an earlier use.</summary>
    /// <param name="route">The route it lies on.</param>
    /// <param name="s">Distance along the route in metres.</param>
    /// <param name="lateral">Offset from the road centre in metres.</param>
    /// <param name="yaw">Extra turn about the vertical in radians.</param>
    public void Place(RouteBuilder route, float s, float lateral, float yaw)
    {
        S = s;
        Lateral = lateral;
        transform.position = new Vector3(route.CenterX(s) + lateral, 0f, s);
        transform.rotation = Quaternion.Euler(0f, (Mathf.Atan(route.Slope(s)) + yaw) * Mathf.Rad2Deg, 0f);
        OnPlaced(route);
    }

    /// <summary>Called by <see cref="Place"/> after the hazard is positioned.</summary>
    protected virtual void OnPlaced(RouteBuilder route) { }

    /// <summary>Called every truck fixed step while the hazard is alive (for motion of its own).</summary>
    public virtual void Tick(RouteBuilder route, float dt) { }

    /// <summary>Called every truck fixed step while the truck is near and low enough to touch it.</summary>
    public abstract void Interact(RouteBuilder route, TruckController truck, float dt);
}
