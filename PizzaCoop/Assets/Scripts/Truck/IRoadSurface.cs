using UnityEngine;

/// <summary>
/// What the truck needs to know about the road. Story 002 supplies curved roads.
/// </summary>
public interface IRoadSurface
{
    /// <summary>World x of the road centre at world z.</summary>
    float CenterX(float z);

    /// <summary>Half the asphalt width in metres.</summary>
    float HalfWidth { get; }
}
