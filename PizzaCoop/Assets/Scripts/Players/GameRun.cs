using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Runs the game scene's start: the join screen, then the countdown, then the run.
/// Implements story-004 (design/game-brief.md, MVP feature 1). Phases: Joining -> Countdown -> Running.
/// Until Running, the truck and the cook are locked and the route's deadline does not tick.
/// Each device drives only its own role: when Start is pressed, the Driver action map is limited to the
/// driver seat's device and the Cook map to the cook seat's device (InputActionMap.devices), so the left
/// stick bound to both Steer and Move reaches only the role its gamepad sits in.
/// </summary>
public class GameRun : MonoBehaviour
{
    private enum Phase { Joining, Countdown, Running }

    [SerializeField] private GameTuning _tuning;
    [Tooltip("Any action of the Driver map: its map is limited to the driver's device.")]
    [SerializeField] private InputActionReference _driverMapAction;
    [Tooltip("Any action of the Cook map: its map is limited to the cook's device.")]
    [SerializeField] private InputActionReference _cookMapAction;
    [Tooltip("Scene link.")]
    [SerializeField] private JoinScreen _join;
    [Tooltip("Scene link.")]
    [SerializeField] private TruckController _truck;
    [Tooltip("Scene link: the cook inside the kitchen on the truck.")]
    [SerializeField] private CookController _cook;
    [Tooltip("Scene link: the route's run, held until the countdown ends.")]
    [SerializeField] private RouteRun _run;

    private Phase _phase;
    private float _left;
    private int _shownNumber;
    private InputActionMap _driverMap;
    private InputActionMap _cookMap;
    // Set by the Start callback, applied in Update: device lists are not changed inside an input callback
    private bool _startRequested;

    private void Awake()
    {
        if (_tuning == null || _driverMapAction == null || _cookMapAction == null || _join == null || _truck == null || _cook == null || _run == null)
        {
            Debug.LogError("GameRun: the tuning, an input action or a scene link is not assigned. Use the GameRun prefab (Assets/Prefabs/GameRun.prefab) and link the join screen, truck, cook and run in the scene.", this);
            enabled = false;
            return;
        }
        _driverMap = _driverMapAction.action.actionMap;
        _cookMap = _cookMapAction.action.actionMap;
        // The maps belong to the input asset, which outlives the scene: start from nobody
        _driverMap.devices = new InputDevice[0];
        _cookMap.devices = new InputDevice[0];
        _truck.ControlLocked = true;
        _cook.ControlLocked = true;
        _run.enabled = false;
        _run.Route.TrafficPaused = true;
    }

    private void OnEnable() => _join.StartRequested += BeginCountdown;

    private void OnDisable() => _join.StartRequested -= BeginCountdown;

    private void OnDestroy()
    {
        if (_driverMap != null) _driverMap.devices = null;
        if (_cookMap != null) _cookMap.devices = null;
    }

    private void BeginCountdown() => _startRequested = true;

    private void ApplyStart()
    {
        _startRequested = false;
        if (_phase != Phase.Joining) return;
        _driverMap.devices = DevicesOf(Seat.Driver);
        _cookMap.devices = DevicesOf(Seat.Cook);
        _join.SetLobbyActive(false);
        _phase = Phase.Countdown;
        _left = _tuning.countdownSeconds;
        _shownNumber = 0;
    }

    private void Update()
    {
        if (_startRequested) ApplyStart();
        if (_phase == Phase.Countdown)
        {
            _left -= Time.deltaTime;
            if (_left > 0f)
            {
                int number = Mathf.CeilToInt(_left);
                if (number != _shownNumber)
                {
                    _shownNumber = number;
                    _join.ShowCountdown(number.ToString());
                }
                return;
            }
            _phase = Phase.Running;
            _left = _tuning.goSeconds;
            _truck.ControlLocked = false;
            _cook.ControlLocked = false;
            _run.enabled = true;
            _run.Route.TrafficPaused = false;
            _join.ShowGo();
        }
        else if (_phase == Phase.Running && _left > 0f)
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) _join.HideCountdown();
        }
    }

    // A keyboard seat also gets the mouse (the cook acts with a click)
    private InputDevice[] DevicesOf(Seat seat)
    {
        List<InputDevice> devices = new List<InputDevice>();
        int? id = _join.Seats.DeviceIn(seat);
        if (id.HasValue)
        {
            InputDevice device = InputSystem.GetDeviceById(id.Value);
            if (device != null) devices.Add(device);
            if (device is Keyboard && Mouse.current != null) devices.Add(Mouse.current);
        }
        return devices.ToArray();
    }
}
