using UnityEngine;

/// <summary>
/// The module sizes of one modelled building (Assets/Data/BuildingModules_A..F.asset): the ground floor, the stackable
/// floor and the roof of a Blender building model, and how far one model bay may be widened to fill a footprint.
/// Used by <see cref="BuildingStack"/>. Story-011 (design/game-brief.md, MVP feature 4). Units: metres.
/// The numbers come from the building scripts in tools/blender/assets (GroundFloor 4 m, Floor 3.5 m, Roof 1.5-3 m on a 14 m footprint).
/// </summary>
[CreateAssetMenu(fileName = "BuildingModules", menuName = "PizzaRush/Building Modules")]
public class BuildingModules : ScriptableObject
{
    [Tooltip("Width and depth of the model's footprint (m).")]
    public float nominalFootprint = 14f;
    [Tooltip("Height of the ground-floor module (m).")]
    public float groundFloorHeight = 4f;
    [Tooltip("Height of one stackable floor module (m).")]
    public float floorHeight = 3.5f;
    [Tooltip("Height of the roof module (m).")]
    public float roofHeight = 2f;
    [Tooltip("A footprint wider than this many times the model's is filled with several bays side by side instead of stretching one bay (windows and doors stay unstretched). 1 = never tile.")]
    public float maxBayStretch = 2f;
}
