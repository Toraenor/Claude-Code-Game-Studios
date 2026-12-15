using UnityEngine;

/// <summary>
/// Every inertia, grip, jolt and threshold value of the kitchen riding the truck.
/// Implements story-005 (design/game-brief.md, MVP feature 3). Defaults are the values of
/// prototypes/pizza-rush-2/config.js and of kitchenStep(), spillRack(), ejectOven() and dropHeld() in index.html.
/// Units: metres, seconds; accelerations in m/s^2, jolts in m/s.
/// </summary>
[CreateAssetMenu(fileName = "KitchenPhysicsTuning", menuName = "PizzaRush/Kitchen Physics Tuning")]
public class KitchenPhysicsTuning : ScriptableObject
{
    [Header("Truck motion into the kitchen")]
    [Tooltip("The truck's change of velocity is reversed and scaled by this before it reaches the kitchen (cartoon exaggeration).")]
    [Min(0f)] public float inertia = 1.3f;
    [Tooltip("Gravity inside the kitchen (m/s^2): floaty on purpose.")]
    [Min(0.1f)] public float gravity = 14f;
    [Tooltip("How quickly the sway gauge follows the push the cook feels (per second).")]
    [Min(0.1f)] public float feltSmoothing = 8f;
    [Tooltip("Seed of the kitchen's chance (bounce scatter, where a spilled box lands).")]
    public int seed = 1;

    [Header("Things on a surface")]
    [Tooltip("Push (m/s^2) a thing resting on the counter or another work surface shrugs off before it slides.")]
    [Min(0f)] public float counterGrip = 6f;
    [Tooltip("Sliding friction on the counter (m/s^2).")]
    [Min(0f)] public float counterSlide = 4f;
    [Tooltip("Push (m/s^2) a thing resting on the floor shrugs off before it slides.")]
    [Min(0f)] public float floorGrip = 8f;
    [Tooltip("Sliding friction on the floor (m/s^2).")]
    [Min(0f)] public float floorSlide = 6f;
    [Tooltip("Below this speed (m/s) a thing counts as at rest, so the grip decides if it starts to slide.")]
    [Min(0f)] public float restSpeed = 0.03f;
    [Tooltip("Share of its radius an item may overhang the counter's edge before it is pushed back.")]
    [Range(0f, 1f)] public float counterOverhang = 0.5f;

    [Header("Bounces")]
    [Tooltip("How much speed a thing keeps when it rebounds off a surface.")]
    [Range(0f, 0.95f)] public float bounce = 0.6f;
    [Tooltip("Landing speed (m/s) under which a thing does not rebound but settles.")]
    [Min(0f)] public float bounceMinSpeed = 0.9f;
    [Tooltip("A rebound throws the thing sideways by up to this share of the landing speed.")]
    [Min(0f)] public float bounceScatter = 0.25f;
    [Tooltip("Speed kept when an item hits a wall.")]
    [Range(0f, 1f)] public float itemWallBounce = 0.4f;
    [Tooltip("Speed kept when an item hits a station.")]
    [Range(0f, 1f)] public float itemStationBounce = 0.3f;
    [Tooltip("Radius of a boxed pizza (m).")]
    public float boxRadius = 0.26f;
    [Tooltip("Radius of a raw ingredient (m).")]
    public float ingredientRadius = 0.12f;

    [Header("Toppings")]
    [Tooltip("A topping added to a pizza sliding faster than this (m/s) misses.")]
    [Min(0f)] public float missSpeed = 0.6f;
    [Tooltip("A topping added to a pizza this far (m) above the counter top (in the air) misses.")]
    [Min(0f)] public float missHeight = 0.03f;

    [Header("The cook")]
    [Tooltip("Push (m/s^2) the cook shrugs off with feet planted.")]
    [Min(0f)] public float cookGrip = 9f;
    [Tooltip("Share of a push over the grip that moves the cook.")]
    [Range(0f, 1f)] public float cookGripShare = 0.5f;
    [Tooltip("Push (m/s^2) that knocks the cook off balance.")]
    [Min(0f)] public float stumbleJolt = 45f;
    [Tooltip("Seconds the cook has no control after stumbling.")]
    [Min(0f)] public float stumbleSeconds = 0.6f;
    [Tooltip("Friction (m/s^2) that slows a cook who has lost control.")]
    [Min(0f)] public float cookSlide = 6f;
    [Tooltip("Height of the kitchen's ceiling above its floor (m). The cook cannot go through it.")]
    [Min(0.5f)] public float ceilingHeight = 2.2f;
    [Tooltip("Height of the cook, feet to head (m): the cook's head stops at the ceiling.")]
    [Min(0.1f)] public float cookHeight = 1f;
    [Tooltip("Share of its speed the cook keeps when bumped into the ceiling and sent back down.")]
    [Range(0f, 1f)] public float cookCeilingBounce = 0.5f;
    [Tooltip("Speed kept when a cook who is thrown about hits a wall or a station.")]
    [Range(0f, 1f)] public float cookCollisionBounce = 0.2f;
    [Tooltip("Share of the landing speed the cook rebounds with.")]
    [Range(0f, 1f)] public float cookBounce = 0.35f;
    [Tooltip("Landing speed (m/s) under which the cook does not rebound.")]
    [Min(0f)] public float cookBounceMinSpeed = 1.2f;

    [Header("What the cook drops")]
    [Tooltip("How far ahead of the cook (m) a dropped item appears.")]
    public float dropAhead = 0.35f;
    [Tooltip("How far (m) from the kitchen's walls a dropped item is kept.")]
    public float dropInset = 0.15f;
    [Tooltip("Height of a dropped item above the cook's feet (m).")]
    public float dropHeight = 0.75f;
    [Tooltip("Upward speed (m/s) of an item knocked out of the cook's hands.")]
    public float knockLift = 2.5f;
    [Tooltip("Forward speed (m/s) of an item knocked out of the cook's hands, on top of the cook's own.")]
    public float knockPush = 1.5f;

    [Header("What an obstacle or a crash knocks loose (steering, drifting and braking never do)")]
    [Tooltip("Upward jolt of the truck floor (m/s) from which an obstacle knocks things loose. Measured: a pothole from about 55 km/h, a speed bump from about 70.")]
    [Min(0f)] public float knockJolt = 2.2f;
    [Tooltip("Jolt (m/s) that knocks the most loose. A crash uses its own severity instead.")]
    [Min(0f)] public float knockJoltMax = 4.5f;
    [Tooltip("Share of everything in the kitchen that a weak hit knocks loose.")]
    [Range(0f, 1f)] public float knockShareMin = 0.25f;
    [Tooltip("Share of everything in the kitchen that the hardest hit knocks loose.")]
    [Range(0f, 1f)] public float knockShareMax = 0.5f;
    [Tooltip("One obstacle or crash counts once: nothing more is knocked loose for this long (s).")]
    [Min(0f)] public float knockCooldown = 1.2f;
    [Tooltip("Speed of a pizza or box thrown off a surface: towards the aisle (x) and up (y), in m/s.")]
    public Vector2 knockThrow = new Vector2(1.8f, 2f);

    [Header("Lost food: out of the back window, where the driver sees it")]
    [Tooltip("Middle of the open back window, in kitchen-local metres.")]
    public Vector3 windowCentre = new Vector3(0f, 1.2f, -2.52f);
    [Tooltip("Half the width and height of the opening (m).")]
    public Vector2 windowHalfSize = new Vector2(0.85f, 0.55f);
    [Tooltip("Time from where it was to the window (s).")]
    [Min(0.05f)] public float exitSeconds = 0.35f;
    [Tooltip("Speed out of the window, backwards (x) and up (y), in m/s.")]
    public Vector2 exitSpeed = new Vector2(2f, 3f);
    [Tooltip("Sideways scatter, plus or minus (m/s).")]
    public float exitScatter = 2f;
    [Tooltip("Share of the truck's speed it keeps: lower and it whips past the driver's camera faster.")]
    [Range(0f, 1f)] public float exitKeepSpeed = 0.85f;
    [Tooltip("It grows to this size outside, so the driver can read it.")]
    public float exitScale = 2.5f;
    [Tooltip("How long it tumbles on the road (s).")]
    public float roadSeconds = 3f;
    [Tooltip("The most pieces out at once; the oldest goes first.")]
    [Min(1)] public int lostMax = 6;

    [Header("Oven and rack")]
    [Tooltip("Where a fallen box starts, beyond the rack's side (m), and how far above its slot (m).")]
    public Vector2 spillOffset = new Vector2(0.3f, 0.1f);
    [Tooltip("Starting velocity of a fallen box (x sideways, y up). x points away from the rack.")]
    public Vector2 spillVelocity = new Vector2(-1.8f, 1.6f);
    [Tooltip("Share of the crash's push that adds to a fallen box (sideways and along the truck).")]
    public float spillCrashShare = 0.5f;
    [Tooltip("A fallen box's speed along the truck varies by up to +/- half of this (m/s).")]
    public float spillScatter = 1f;
    [Tooltip("Where a pizza thrown off the oven starts, beyond the oven's side (m), and how far above the oven top (m).")]
    public Vector2 ejectOffset = new Vector2(0.25f, 0.05f);
    [Tooltip("Starting velocity of a thrown pizza (x sideways, y up). x points away from the oven.")]
    public Vector2 ejectVelocity = new Vector2(-1.6f, 2.5f);
    [Tooltip("A thrown pizza's sideways speed varies by up to +/- half of this (m/s).")]
    public float ejectScatterX = 1f;
    [Tooltip("A thrown pizza's speed along the truck varies by up to +/- half of this (m/s).")]
    public float ejectScatterZ = 1.5f;
}
