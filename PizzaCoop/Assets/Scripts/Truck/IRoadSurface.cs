using UnityEngine;

/// <summary>
/// What the truck needs to know about the road. Story 002 supplies curved roads with ramps.
/// </summary>
public interface IRoadSurface
{
    /// <summary>World x of the road centre at world z.</summary>
    float CenterX(float z);

    /// <summary>Half the asphalt width in metres.</summary>
    float HalfWidth { get; }

    /// <summary>Height of the driving surface at world z in metres (0 on flat road, above 0 on a ramp).</summary>
    float HeightAt(float z);
}
