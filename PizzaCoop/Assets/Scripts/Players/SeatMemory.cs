using UnityEngine.InputSystem;

/// <summary>
/// Remembers who sat where across a scene reload, so Retry can skip the join screen and start straight into the
/// countdown with the same devices (design/ux/alpha-player-flow.md, End screen). Cleared when the player goes back
/// to the main menu or asks for new seats.
/// </summary>
public static class SeatMemory
{
    private static int? _driver, _cook;
    private static bool _retry;

    /// <summary>True when the next join screen should refill the seats and start by itself.</summary>
    public static bool RetryPending => _retry && (_driver.HasValue || _cook.HasValue);

    /// <summary>Stores the seats of the run that is starting.</summary>
    public static void Store(SeatAssignment seats)
    {
        _driver = seats.DeviceIn(Seat.Driver);
        _cook = seats.DeviceIn(Seat.Cook);
        _retry = false;
    }

    /// <summary>Asks the next join screen to start with the stored seats.</summary>
    public static void RequestRetry() => _retry = true;

    /// <summary>Forgets everything.</summary>
    public static void Clear()
    {
        _driver = _cook = null;
        _retry = false;
    }

    /// <summary>Puts the stored devices back into the seats (a device that vanished leaves its seat free). Returns true if both seats are full.</summary>
    public static bool Restore(SeatAssignment seats)
    {
        _retry = false;
        bool cookOk = _cook.HasValue && InputSystem.GetDeviceById(_cook.Value) != null;
        bool driverOk = _driver.HasValue && InputSystem.GetDeviceById(_driver.Value) != null;
        if (cookOk) seats.TryJoin(_cook.Value, true);
        if (driverOk) seats.TryJoin(_driver.Value, true);
        // TryJoin fills the Cook seat first: a lone Driver has to move over
        if (!cookOk && driverOk) seats.Swap();
        return seats.IsFull;
    }
}
