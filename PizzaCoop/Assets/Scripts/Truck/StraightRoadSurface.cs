using UnityEngine;

/// <summary>
/// Straight road along +Z with its centre at x = 0. Default for the driving test scene.
/// It is the adapter that gives the one-dimensional road to the free-space <see cref="IRoadSurface"/>.
/// </summary>
public class StraightRoadSurface : MonoBehaviour, IRoadSurface
{
    [Tooltip("Half the asphalt width (m). 5.4 = three 3.6 m lanes.")]
    [SerializeField] private float _halfWidth = 5.4f;

    /// <summary>Half the asphalt width in metres.</summary>
    public float HalfWidth => _halfWidth;

    /// <inheritdoc/>
    public SurfaceKind KindAt(Vector2 position, float edgeMargin) =>
        Mathf.Abs(position.x) > _halfWidth - edgeMargin ? SurfaceKind.Sidewalk : SurfaceKind.Asphalt;

    /// <inheritdoc/>
    public float HeightAt(Vector2 position) => 0f;

    /// <inheritdoc/>
    public float OffroadSpeedScale(SurfaceKind kind) => 1f;

    /// <inheritdoc/>
    public bool TryGetGuideHeading(Vector2 position, out float heading)
    {
        heading = 0f;
        return true;
    }

    /// <inheritdoc/>
    public void NearestRoad(Vector2 position, out Vector2 point, out float heading)
    {
        point = new Vector2(0f, position.y);
        heading = 0f;
    }
}
