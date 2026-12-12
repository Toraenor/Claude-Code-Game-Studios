using UnityEngine;

/// <summary>
/// Every tuning value for the route, its hazards, its traffic and the run (deadline).
/// Implements story-002 (design/game-brief.md, MVP feature 4). Defaults are the values of
/// prototypes/pizza-rush-2/config.js and generate() / roadCollisions() in index.html.
/// Units: metres, seconds, m/s, radians unless a tooltip says otherwise. "s" is the distance
/// along the route, which is the world z.
/// </summary>
[CreateAssetMenu(fileName = "RouteTuning", menuName = "PizzaRush/Route Tuning")]
public class RouteTuning : ScriptableObject
{
    [Header("Run")]
    [Tooltip("Same seed, same route and same hazards.")]
    public int seed = 1;
    [Tooltip("Metres from the start line to the finish line.")]
    public float routeLength = 3200f;
    [Tooltip("Seconds to reach the finish; reaching 0 first ends the run as a loss.")]
    public float deadline = 200f;

    [Header("Road")]
    [Tooltip("Width of each of the three lanes (m). The asphalt is 3 lanes wide.")]
    public float laneWidth = 3.6f;
    [Tooltip("Gravel between the asphalt and the fence (m).")]
    public float shoulder = 3.5f;
    [Tooltip("Height of the fence (m).")]
    public float fenceHeight = 0.85f;
    [Tooltip("Metres of road built before the start line.")]
    public float roadBehindStart = 80f;
    [Tooltip("Metres of road built after the finish line.")]
    public float roadBeyondFinish = 300f;
    [Tooltip("Distance between road mesh cross sections (m).")]
    public float meshStep = 3f;

    [Header("Bends: centre x = amplitude(s) x (long wave x its weight + short wave x its weight)")]
    [Tooltip("Bend amplitude at the start (m): gentle.")]
    public float curveStart = 3f;
    [Tooltip("Bend amplitude at the finish (m): tighter.")]
    public float curveEnd = 26f;
    [Tooltip("Wavelength divisor of the long wave (the wave is sin(s / this + phase)).")]
    public float curveLongScale = 150f;
    [Tooltip("Phase of the long wave (rad).")]
    public float curveLongPhase = 1f;
    [Tooltip("Share of the long wave.")]
    public float curveLongWeight = 0.6f;
    [Tooltip("Wavelength divisor of the short wave.")]
    public float curveShortScale = 45f;
    [Tooltip("Share of the short wave.")]
    public float curveShortWeight = 0.4f;

    [Header("Hazard placement")]
    [Tooltip("Distance of the first hazard from the start (m).")]
    public float firstHazardS = 70f;
    [Tooltip("No hazard within this distance of the finish (m).")]
    public float endClearance = 60f;
    [Tooltip("Metres between hazards at the start.")]
    public float gapStart = 55f;
    [Tooltip("Metres between hazards at the finish.")]
    public float gapEnd = 26f;
    [Tooltip("Gap is multiplied by 1 +- this (random).")]
    public float gapJitter = 0.3f;
    [Tooltip("Speed bumps appear from this share of the route.")]
    public float speedBumpFrom = 0.3f;
    [Tooltip("Oil slicks appear from this share of the route.")]
    public float oilFrom = 0.4f;
    [Tooltip("Hazard roll (0..1): below this is a speed bump (from its share of the route).")]
    public float speedBumpRoll = 0.12f;
    [Tooltip("Below this (and above the speed bump roll) is an oil slick (from its share of the route).")]
    public float oilRoll = 0.22f;
    [Tooltip("Below this is a pothole.")]
    public float potholeRoll = 0.45f;
    [Tooltip("Below this is a cone line; above it, a car.")]
    public float coneRoll = 0.64f;
    [Tooltip("Sideways scatter of a pothole around its lane centre (m, total width).")]
    public float potholeScatter = 1.6f;
    [Tooltip("Random turn of a pothole or oil slick (rad, up to).")]
    public float hazardYawRange = 3f;
    [Tooltip("Cones per line.")]
    public int coneCount = 3;
    [Tooltip("Metres between cones along the road.")]
    public float coneSpacing = 3f;
    [Tooltip("Metres between cones across the road.")]
    public float coneStagger = 1f;

    [Header("Ramps (full width, last third)")]
    public int rampCount = 3;
    [Tooltip("First ramp, as a share of the route.")]
    public float rampFirstAt = 0.68f;
    [Tooltip("Share of the route between ramps.")]
    public float rampSpacing = 0.1f;
    [Tooltip("Random shift of each ramp (m, up to).")]
    public float rampJitter = 40f;
    public float rampLength = 7f;
    public float rampHeight = 1.1f;
    [Tooltip("No other hazard this close before or after a ramp (m).")]
    public float rampClearance = 50f;

    [Header("Traffic")]
    [Tooltip("Tractors appear from this share of the route.")]
    public float tractorFrom = 0.45f;
    [Tooltip("Chance a car is a tractor once they appear.")]
    public float tractorChance = 0.25f;
    [Tooltip("Chance a non-tractor car is a van; otherwise a sedan.")]
    public float vanChance = 0.35f;
    public float carSpeedMin = 11f;
    public float carSpeedMax = 17f;
    [Tooltip("Tractors always drive this fast (m/s).")]
    public float tractorSpeed = 7f;
    [Tooltip("Width (x) and length (y) of each car's hit box (m).")]
    public Vector2 sedanSize = new Vector2(1.9f, 4.2f);
    public Vector2 vanSize = new Vector2(2.1f, 5.2f);
    public Vector2 tractorSize = new Vector2(2.3f, 3.9f);
    [Tooltip("Body colours cars are painted with, picked from the seed.")]
    public Color[] carColors =
    {
        new Color(0.247f, 0.498f, 0.839f), new Color(0.910f, 0.714f, 0.169f), new Color(0.478f, 0.353f, 0.804f),
        new Color(0.184f, 0.639f, 0.478f), new Color(0.894f, 0.416f, 0.627f),
    };
    [Tooltip("Cars start driving when the truck is this close behind them (m).")]
    public float carActivateDistance = 160f;
    [Tooltip("Cars change lane from this share of the route.")]
    public float laneChangeFrom = 0.45f;
    [Tooltip("Lane changes per car per second.")]
    public float laneChangeRate = 0.2f;
    [Tooltip("Sideways speed of a lane change (m/s).")]
    public float laneChangeSpeed = 1.6f;
    [Tooltip("A car eases back to its own speed at this rate (1/s).")]
    public float carSpeedRecovery = 0.8f;

    [Header("Activity window (only this much of the route is alive)")]
    [Tooltip("Hazards and decor this far ahead of the truck exist (m).")]
    public float aheadDistance = 220f;
    [Tooltip("... and this far behind (m).")]
    public float behindDistance = 40f;
    [Tooltip("Hazards only act on the truck within this distance (m).")]
    public float hazardReach = 12f;

    [Header("Truck hit box")]
    [Tooltip("Width of the truck for crashes (m).")]
    public float truckWidth = 2.6f;
    [Tooltip("Length of the truck for crashes (m).")]
    public float truckLength = 6.4f;
    [Tooltip("Where the middle of the truck's hit box is, ahead of the truck's origin (m, negative = behind).")]
    public float truckBodyCenterZ = -0.55f;
    [Tooltip("The truck only touches ground hazards and cars while its floor is below this height (m).")]
    public float hazardMaxHeight = 0.6f;

    [Header("Potholes and bumps (body kick, m/s)")]
    [Tooltip("Pothole kick at top speed.")]
    public float potholeKick = 4.5f;
    [Tooltip("Share of the pothole kick that is left at standstill.")]
    public float potholeKickBase = 0.3f;
    [Tooltip("Extra metres either side of the truck's width a pothole still catches.")]
    public float potholeMargin = 0.5f;
    [Tooltip("Random spin from a pothole at top speed (rad/s, total range).")]
    public float potholeSpin = 0.4f;
    [Tooltip("Speed bump kick at top speed, each axle.")]
    public float speedBumpKick = 5.5f;
    [Tooltip("The kick grows with (speed / top speed) to this power.")]
    public float speedBumpKickPower = 1.5f;
    [Tooltip("Kick added at any speed.")]
    public float speedBumpKickBase = 0.3f;
    [Tooltip("Front axle, metres ahead of the truck's hit-box middle.")]
    public float frontAxle = 2.3f;
    [Tooltip("Rear axle, metres from the truck's hit-box middle (negative = behind).")]
    public float rearAxle = -2.2f;
    [Tooltip("Speed bump length along the road (m).")]
    public float speedBumpLength = 0.9f;
    [Tooltip("Gravel judder at top speed.")]
    public float rumbleKick = 1f;
    [Tooltip("Chance per second of a judder while on the gravel.")]
    public float rumbleRate = 9f;
    [Tooltip("No judder below this speed (m/s).")]
    public float rumbleMinSpeed = 3f;

    [Header("Cones")]
    [Tooltip("Cone kick: this x (base + speed / top speed).")]
    public float coneKick = 1.2f;
    public float coneKickBase = 0.4f;
    [Tooltip("The truck keeps this share of its speed after a cone.")]
    public float coneSpeedKept = 0.95f;
    [Tooltip("Extra metres around the truck's size a cone still catches.")]
    public float coneMargin = 0.3f;
    [Tooltip("Sideways launch of a knocked cone: base + speed x factor (m/s).")]
    public float coneKnockSide = 3f;
    public float coneKnockSideFactor = 0.3f;
    [Tooltip("Forward launch of a knocked cone: speed x factor.")]
    public float coneKnockForwardFactor = 0.8f;
    [Tooltip("Upward launch of a knocked cone: base + speed x factor.")]
    public float coneKnockUp = 3f;
    public float coneKnockUpFactor = 0.2f;
    public float coneGravity = 9.8f;
    [Tooltip("Sliding friction of a knocked cone on the ground (1/s).")]
    public float coneGroundFriction = 4f;
    [Tooltip("Tumble of a knocked cone in the air (rad/s).")]
    public float coneSpin = 8f;
    [Tooltip("Tumble on the ground, as a share of the airborne tumble.")]
    public float coneGroundSpinFactor = 0.1f;

    [Header("Oil")]
    [Tooltip("Spin kick at top speed (rad/s).")]
    public float oilSpin = 1.2f;
    [Tooltip("Share of the spin left at standstill.")]
    public float oilSpinBase = 0.3f;
    [Tooltip("Seconds the grip stays low after leaving the slick.")]
    public float oilSeconds = 0.7f;
    [Tooltip("Half length of the slick for hits (m).")]
    public float oilHalfLength = 2.4f;
    [Tooltip("Half width of the slick for hits (m).")]
    public float oilHalfWidth = 2.6f;

    [Header("Crashes")]
    [Tooltip("Fence: sideways speed into it that counts as a crash (m/s).")]
    public float fenceCrashSpeed = 1.5f;
    [Tooltip("Share of the sideways speed bounced back.")]
    public float fenceBounce = 0.4f;
    [Tooltip("Forward speed kept after a fence crash.")]
    public float fenceForwardKept = 0.85f;
    [Tooltip("How much the heading turns toward the road after a fence crash (0..1).")]
    public float fenceHeadingBlend = 0.6f;
    [Tooltip("Fence kick: base + sideways speed x factor.")]
    public float fenceKickBase = 1f;
    public float fenceKickFactor = 0.3f;
    [Tooltip("Hitting a car's back at more than this relative speed is a crash (m/s).")]
    public float carCrashSpeed = 1.5f;
    [Tooltip("Seconds before the same car can count another crash.")]
    public float carCrashCooldown = 0.5f;
    [Tooltip("The car is pushed forward by this share of the relative speed.")]
    public float carPush = 0.4f;
    [Tooltip("After a rear crash the truck keeps the car's speed minus this (m/s).")]
    public float carRearBounce = 4f;
    [Tooltip("Car kick: base + relative speed x factor.")]
    public float carKickBase = 1f;
    public float carKickFactor = 0.15f;
    [Tooltip("Sideways shove of a scrape (m/s).")]
    public float scrapeShove = 6f;
    [Tooltip("How far a scrape pushes the car's own lane offset (m).")]
    public float scrapeCarShift = 0.4f;
    [Tooltip("A truck that bumps a car from behind leaves the car this much slower than the truck (m/s).")]
    public float carBumpedSlower = 1f;

    [Header("Look")]
    [Tooltip("Distance between lane dashes, start to start (m).")]
    public float dashPeriod = 9f;
    public float dashLength = 4f;
    public float dashWidth = 0.1f;
    [Tooltip("Edge line width and distance from the asphalt edge (m).")]
    public float edgeLineWidth = 0.2f;
    public float edgeLineInset = 0.15f;
    [Tooltip("Height step between road layers: gravel 0, asphalt 1 step, markings 2 steps, ground -1 step (m).")]
    public float layerHeight = 0.03f;
    [Tooltip("Depth of the start line and of each finish-line stripe along the road (m).")]
    public float lineDepth = 0.6f;
    [Tooltip("Depth of the start line (m).")]
    public float startLineDepth = 2f;
    [Tooltip("Distance between the two finish-line stripes, start to start (m).")]
    public float finishStripeStep = 1.2f;
    [Tooltip("Metres between decor slots along the route (two sides each).")]
    public float decorSpacing = 12f;
    [Tooltip("Decor sits this far beyond the fence (m, from).")]
    public float decorOffsetMin = 3f;
    [Tooltip("... to this far (m).")]
    public float decorOffsetMax = 16f;

    /// <summary>Half the asphalt width in metres (three lanes).</summary>
    public float RoadHalf => laneWidth * 1.5f;

    /// <summary>Hit box (x = width, y = length) of a traffic car kind.</summary>
    public Vector2 CarSize(CarKind kind) => kind == CarKind.Van ? vanSize : kind == CarKind.Tractor ? tractorSize : sedanSize;
}
