using UnityEngine;

/// <summary>
/// Every tuning value of the city district: the street grid, the block pieces, the surfaces, the shortcuts,
/// the hazards and the traffic loops. Implements story-007 (design/game-brief.md, MVP feature 4, revised after play:
/// the driver crosses a small city freely). The numbers are starting values to tune by playing.
/// Units: metres, seconds, m/s unless a tooltip says otherwise. Hazard, car and truck-box values stay in RouteTuning.
/// </summary>
[CreateAssetMenu(fileName = "CityTuning", menuName = "PizzaRush/City Tuning")]
public class CityTuning : ScriptableObject
{
    [Header("Grid (same seed, same city)")]
    public int seed = 7;
    [Tooltip("Blocks along x and along z. There is one more street than blocks in each direction.")]
    public int blocksX = 4;
    public int blocksZ = 4;
    [Tooltip("Side of a square block, sidewalks included (m).")]
    public float blockSize = 105f;
    [Tooltip("Asphalt width of a street (m). Two traffic lanes, one each way.")]
    public float streetWidth = 16f;
    [Tooltip("Sidewalk between the street and the buildings (m).")]
    public float sidewalkWidth = 4f;

    [Header("Surfaces")]
    [Tooltip("Share of the truck's off-road top speed on a sidewalk (1 = like the old gravel).")]
    public float sidewalkSlowdown = 1f;
    [Tooltip("Same, on grass and in the canal.")]
    public float parkSlowdown = 1f;

    [Header("Block pieces")]
    [Tooltip("Chance a block that is not a shortcut is a park instead of buildings.")]
    [Range(0f, 1f)] public float parkChance = 0.2f;
    [Tooltip("Buildings per side of a block's inner area (lots per side).")]
    public int lotsPerSide = 2;
    public float buildingHeightMin = 12f;
    public float buildingHeightMax = 40f;
    [Tooltip("Height of the wall around the district (m).")]
    public float boundaryWallHeight = 4f;
    [Tooltip("Thickness of the wall around the district (m).")]
    public float boundaryWallThickness = 2f;
    [Tooltip("Average distance between trees in a park (m).")]
    public float treeSpacing = 15f;
    [Tooltip("Half size of a tree's trunk for crashes (m); the trunk is 0.5 m across, so 0.25 touches it exactly.")]
    public float treeTrunkHalfSize = 0.25f;
    [Tooltip("Distance between street lamps and hydrants along a block side (m).")]
    public float furnitureSpacing = 26f;
    [Tooltip("Half size of a street lamp's pole for crashes (m); the pole is 0.2 m across.")]
    public float furnitureHalfSize = 0.1f;
    [Tooltip("Half size of a hydrant for crashes (m); it is 0.6 m across.")]
    public float hydrantHalfSize = 0.3f;
    [Tooltip("Furniture stands this far in from the street edge, on the sidewalk (m).")]
    public float furnitureInset = 0.8f;

    [Header("Storm drains (decorative, no crash shape; placed from their own generator)")]
    [Tooltip("Average distance between storm drains along one side of a street (m).")]
    public float stormDrainSpacing = 48f;
    [Tooltip("Random shift of that spacing, plus or minus (m).")]
    public float stormDrainJitter = 8f;
    [Tooltip("Distance of a drain's centre from the asphalt edge, towards the street (m).")]
    public float stormDrainEdgeInset = 0.55f;
    [Tooltip("No drain within this distance of a crossing (m).")]
    public float stormDrainCrossingClear = 12f;
    [Tooltip("No drain within this distance of a lamp or a hydrant (m).")]
    public float stormDrainFurnitureClear = 3f;
    [Tooltip("No drain within this distance of a hazard (m).")]
    public float stormDrainHazardClear = 3.5f;
    [Tooltip("Seed offset of the drain generator, so it never shares the layout's random stream.")]
    public int stormDrainSeedOffset = 51251;

    [Header("Bushes and hay bales (decoration the truck drives through: no crash shape; placed from their own generator)")]
    [Tooltip("Average distance between bushes along a block's sidewalk (buildings) or inside its edge (parks) (m).")]
    public float bushSpacing = 16f;
    [Tooltip("Chance a bush spot is used.")]
    [Range(0f, 1f)] public float bushChance = 0.6f;
    [Tooltip("Bushes by the buildings stand this far out from the building line, on the sidewalk (m).")]
    public float bushInset = 1f;
    [Tooltip("Bushes in a park stand this far inside the park's edge (m).")]
    public float parkBushInset = 1.3f;
    [Tooltip("Hay bales in each park block.")]
    public int hayBalesPerPark = 3;
    [Tooltip("No bush or hay bale within this distance of an alley, a path or a canal (m).")]
    public float decorPathClear = 4f;
    [Tooltip("No bush or hay bale within this distance of a lamp, a hydrant or a storm drain (m).")]
    public float decorFurnitureClear = 2.5f;
    [Tooltip("No bush or hay bale within this distance of a tree (m).")]
    public float decorTreeClear = 3f;
    [Tooltip("Seed offset of the decoration generator, so it never shares the layout's random stream.")]
    public int decorSeedOffset = 90211;

    [Header("Shortcuts (blocks picked by the seed), each riskier than the street")]
    [Tooltip("Alleys: a narrow asphalt lane cutting through a block of buildings, with hazards in it.")]
    public int alleyBlocks = 2;
    public float alleyWidth = 8f;
    [Tooltip("Hazards lying in each alley.")]
    public int alleyHazards = 3;
    [Tooltip("Park paths: a narrow paved path cutting through a park, trees on both sides.")]
    public int parkPathBlocks = 1;
    public float parkPathWidth = 7f;
    [Tooltip("Jumps: a park path with a canal across it and a ramp before the canal.")]
    public int jumpBlocks = 1;
    [Tooltip("Width of the canal the ramp has to clear (m).")]
    public float canalWidth = 9f;

    [Header("Hazards on the streets")]
    [Tooltip("Chance a street segment (between two crossings) has a hazard.")]
    [Range(0f, 1f)] public float hazardChance = 0.55f;
    [Tooltip("No hazard within this distance of a crossing (m).")]
    public float hazardCrossingClear = 14f;
    [Tooltip("No hazard within this distance of the start (m).")]
    public float hazardStartClear = 45f;
    [Tooltip("Relative weights of what a hazard is.")]
    public float speedBumpWeight = 1f;
    public float oilWeight = 1f;
    public float potholeWeight = 2f;
    public float coneWeight = 2f;
    [Tooltip("Sideways scatter of a street hazard around its lane centre (m, total width).")]
    public float hazardScatter = 2f;

    [Header("Traffic loops (a ring of waypoints along a street: out in one lane, back in the other)")]
    [Tooltip("How many of the streets get a loop.")]
    public int loopCount = 8;
    [Tooltip("Cars on each loop.")]
    public int carsPerLoop = 2;
    [Tooltip("Speed of a loop's cars (m/s), picked per loop from the seed.")]
    public float loopSpeedMin = 8f;
    public float loopSpeedMax = 14f;
    [Tooltip("Distance of a lane's centre from the street's centre line (m).")]
    public float laneOffset = 4f;
    [Tooltip("Waypoints in each half-circle where a loop turns round.")]
    public int turnWaypoints = 6;
    [Tooltip("Chance a car is a van; otherwise a sedan (or a tractor).")]
    [Range(0f, 1f)] public float vanChance = 0.3f;
    [Tooltip("Chance a car is a slow tractor; it drives at the tractor speed of RouteTuning.")]
    [Range(0f, 1f)] public float tractorChance = 0.1f;

    [Header("Walls")]
    [Tooltip("A wall or building hit at less than this speed into it is a soft contact, not a crash (m/s).")]
    public float wallCrashSpeed = 1.5f;

    [Header("Look")]
    [Tooltip("Height step between layers: ground -1 step, sidewalk 0, asphalt and grass 1, paths 2, markings 3 (m).")]
    public float layerHeight = 0.03f;
    [Tooltip("Distance between lane dashes on a street's centre line, start to start (m).")]
    public float dashPeriod = 9f;
    public float dashLength = 4f;
    public float dashWidth = 0.18f;

    /// <summary>Distance between two street centre lines (m).</summary>
    public float Pitch => blockSize + streetWidth;

    /// <summary>Width (x) of the district in metres, from outer edge to outer edge.</summary>
    public float SizeX => blocksX * Pitch + streetWidth;

    /// <summary>Depth (z) of the district in metres.</summary>
    public float SizeZ => blocksZ * Pitch + streetWidth;
}
