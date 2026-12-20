using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Runs the game scene's start: the join screen, then the countdown, then the run, then the end.
/// Implements story-004 (design/game-brief.md, MVP feature 1) and, for the end, story-005 (Goal and fail state):
/// the route's run reports the finish or the deadline (<see cref="RouteRun.OnRunEnded"/>); this decides win or lose
/// from the orders in the rack and shows the end screen. Phases: Joining -> Countdown -> Running -> Ended.
/// Until Running, the truck and the cook are locked and the route's deadline does not tick.
/// Each device drives only its own role: when Start is pressed, the Driver action map is limited to the
/// driver seat's device and the Cook map to the cook seat's device (InputActionMap.devices), so the left
/// stick bound to both Steer and Move reaches only the role its gamepad sits in.
/// </summary>
public class GameRun : MonoBehaviour
{
    private enum Phase { Joining, Countdown, Running, Ended }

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
    [Tooltip("Scene link: the route's or the city's run, held until the countdown ends.")]
    [SerializeField] private DriveRun _run;
    [Tooltip("Scene link: the kitchen whose rack holds the boxed orders.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link: shown when the run ends.")]
    [SerializeField] private EndScreen _endScreen;
    [Tooltip("Scene link, optional (story 019): the shift's loader, which saves a delivery shift's result. Empty: nothing is saved.")]
    [SerializeField] private ShiftLoader _shift;

    private Phase _phase;
    private int _crashes, _dropped;
    private float _topSpeed;
    private float _left;
    private int _shownNumber;
    private InputActionMap _driverMap;
    private InputActionMap _cookMap;
    // Set by the Start callback, applied in Update: device lists are not changed inside an input callback
    private bool _startRequested;

    private void Awake()
    {
        if (_tuning == null || _driverMapAction == null || _cookMapAction == null || _join == null || _truck == null || _cook == null || _run == null || _kitchen == null || _endScreen == null)
        {
            Debug.LogError("GameRun: the tuning, an input action or a scene link is not assigned. Use the GameRun prefab (Assets/Prefabs/GameRun.prefab) and link the join screen, truck, cook, run, kitchen and end screen in the scene.", this);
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
        _run.TrafficPaused = true;
    }

    /// <summary>True while the countdown or the run is on, so the pause menu may open.</summary>
    public bool CanPause => _phase == Phase.Countdown || _phase == Phase.Running;

    /// <summary>Switches the Driver and Cook input maps off (the pause menu is open) or back on.</summary>
    public void SetGameInputPaused(bool paused)
    {
        if (_phase == Phase.Joining) return;
        if (paused) { _driverMap.Disable(); _cookMap.Disable(); }
        else { _driverMap.Enable(); _cookMap.Enable(); }
    }

    private void OnEnable()
    {
        _truck.OnHit += CountHit;
        _kitchen.HeldDropped += CountDrop;
        _join.StartRequested += BeginCountdown;
        _run.OnRunEnded += EndRun;
    }

    private void CountHit(TruckHit hit) { if (hit.IsCrash) _crashes++; }
    private void CountDrop() => _dropped++;

    private void OnDisable()
    {
        _truck.OnHit -= CountHit;
        _kitchen.HeldDropped -= CountDrop;
        _join.StartRequested -= BeginCountdown;
        _run.OnRunEnded -= EndRun;
    }

    // The route: win across the finish before the deadline with every order boxed in the rack, anything else loses.
    // The delivery shift (story 018): Finished means the clock ran out with at least one star, TimedOut with none.
    private void EndRun(RunState result)
    {
        _phase = Phase.Ended;
        _cook.ControlLocked = true;
        int ordered = _kitchen.Orders.Orders.Count;
        DeliveryRun delivery = _run as DeliveryRun;
        RunOutcome outcome = result == RunState.TimedOut ? RunOutcome.LostTimeUp
            : delivery != null || _kitchen.AllBoxedInRack ? RunOutcome.Won : RunOutcome.LostOrdersMissing;
        RunStats stats = new RunStats
        {
            Outcome = outcome, Boxed = delivery != null ? _kitchen.Orders.BoxedCount : _kitchen.BoxesInRack, Ordered = ordered, Crashes = _crashes, Dropped = _dropped,
            TopSpeedKmh = _topSpeed * 3.6f,
            Delivered = delivery != null ? delivery.Delivered : 0,
            Lost = delivery != null ? delivery.Lost : 0,
            Score = delivery != null ? delivery.Score : 0,
            StarPoints = delivery != null ? delivery.Tuning.starPoints : null,
        };
        // Story 019: the result is saved as soon as the shift ends
        ShiftEnd shiftEnd = delivery != null && _shift != null && _shift.Shift != null ? _shift.Record(delivery.Stars, delivery.Delivered) : null;
        _endScreen.Show(stats, shiftEnd);
    }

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
        SeatMemory.Store(_join.Seats);
        _phase = Phase.Countdown;
        _left = _tuning.countdownSeconds;
        _shownNumber = 0;
    }

    private void Update()
    {
        if (_startRequested) ApplyStart();
        if (_phase == Phase.Running) _topSpeed = Mathf.Max(_topSpeed, Mathf.Abs(_truck.ForwardSpeed));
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
                    AudioDirector.Play(Sfx.Tick);
                }
                return;
            }
            _phase = Phase.Running;
            _left = _tuning.goSeconds;
            _truck.ControlLocked = false;
            _cook.ControlLocked = false;
            _run.enabled = true;
            _run.TrafficPaused = false;
            _join.ShowGo();
            AudioDirector.Play(Sfx.Go);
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
