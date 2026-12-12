using UnityEngine;

/// <summary>
/// Values of the two-player game scene: the countdown, the split screen and the cook's camera.
/// Implements story-004 (design/game-brief.md, MVP feature 1 and "Look"). The cook camera values
/// follow cookCam in prototypes/pizza-rush-2/index.html (height 6.6 over the truck body and tilted
/// 1.0 rad = 57 deg down; field of view 52), here in the kitchen's frame where the floor is y = 0.
/// </summary>
[CreateAssetMenu(fileName = "GameTuning", menuName = "PizzaRush/Game Tuning")]
public class GameTuning : ScriptableObject
{
    [Header("Start")]
    [Tooltip("Seconds counted down after Start, during which neither player can act.")]
    [Min(0.5f)] public float countdownSeconds = 3f;
    [Tooltip("Seconds the GO message stays after the countdown.")]
    [Min(0f)] public float goSeconds = 0.8f;

    [Header("Split screen (viewport rects, 0..1)")]
    public Rect cookViewport = new Rect(0f, 0f, 0.5f, 1f);
    public Rect driverViewport = new Rect(0.5f, 0f, 0.5f, 1f);

    [Header("Cook camera (kitchen-local, floor = y 0, +z toward the cab)")]
    [Tooltip("x is shifted to the right so the kitchen sits in the left part of the view, clear of the order board.")]
    public Vector3 cookCameraPosition = new Vector3(0.7f, 6f, -4.6f);
    [Tooltip("Degrees the camera is tilted down.")]
    public float cookCameraPitch = 57.3f;
    public float cookCameraFieldOfView = 52f;

    [Header("Cut-away layers (unnamed layers; names are optional)")]
    [Tooltip("Roof and upper walls: the driver's camera draws them, the cook's does not.")]
    [Range(6, 31)] public int cutAwayLayer = 6;
    [Tooltip("Kitchen floor and low walls: only the cook's camera draws them.")]
    [Range(6, 31)] public int cookOnlyLayer = 7;
    [Tooltip("Names given to the two layers in Project Settings > Tags and Layers by the Game scene builder.")]
    public string cutAwayLayerName = "CutAway";
    public string cookOnlyLayerName = "CookOnly";
}
