using UnityEngine;

/// <summary>
/// Values of the truck's wheel animation (story 010, design/game-brief.md MVP feature 2). Assets/Data/WheelTuning.asset.
/// </summary>
[CreateAssetMenu(fileName = "WheelTuning", menuName = "PizzaRush/Wheel Tuning")]
public class WheelTuning : ScriptableObject
{
    [Tooltip("Radius of the wheel in the model (m). Spin angle = distance driven / radius. The Blender model's tyres are 0.55 m.")]
    [Min(0.1f)] public float wheelRadius = 0.55f;
    [Tooltip("Front wheel angle shown = the truck's steering angle times this. 1 is the real angle; more exaggerates the turn.")]
    [Min(0f)] public float steerScale = 1f;
    [Tooltip("Most the front wheels are shown turned, in degrees.")]
    [Range(0f, 90f)] public float maxSteerDegrees = 45f;
}
