using UnityEngine;

/// <summary>
/// Straight road along +Z with its centre at x = 0. Default for the driving test scene.
/// </summary>
public class StraightRoadSurface : MonoBehaviour, IRoadSurface
{
    [Tooltip("Half the asphalt width (m). 5.4 = three 3.6 m lanes.")]
    [SerializeField] private float _halfWidth = 5.4f;

    /// <inheritdoc/>
    public float CenterX(float z) => 0f;

    /// <inheritdoc/>
    public float HalfWidth => _halfWidth;

    /// <inheritdoc/>
    public float HeightAt(float z) => 0f;
}
