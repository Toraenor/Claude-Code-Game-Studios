/// <summary>The two roles a player can take.</summary>
public enum Seat
{
    /// <summary>Steers the truck.</summary>
    Driver,
    /// <summary>Cooks in the kitchen.</summary>
    Cook,
}

/// <summary>
/// Who sits in which seat, by device. Plain C# (no engine types): a device is just an id.
/// Implements story-004 (design/game-brief.md, MVP feature 1), ported from seats / join() / seatOf()
/// and the title scene of prototypes/pizza-rush-2/index.html: a device takes the next free seat
/// (Cook, then Driver: the order of the join cards, left to right), seats can be swapped and left.
/// </summary>
public class SeatAssignment
{
    private int? _driver;
    private int? _cook;

    /// <summary>Raised after any change to who sits where.</summary>
    public event System.Action Changed;

    /// <summary>The device in the given seat, or null if it is free.</summary>
    public int? DeviceIn(Seat seat) => seat == Seat.Driver ? _driver : _cook;

    /// <summary>True when both seats are taken.</summary>
    public bool IsFull => _driver.HasValue && _cook.HasValue;

    /// <summary>The seat this device holds (the Driver seat if it holds both), or null.</summary>
    public Seat? SeatOf(int device)
    {
        if (_driver == device) return Seat.Driver;
        if (_cook == device) return Seat.Cook;
        return null;
    }

    /// <summary>
    /// Puts the device in the next free seat (Cook, then Driver, as the join cards read left to right).
    /// A device that already sits somewhere may only take the other seat if <paramref name="mayTakeBoth"/>
    /// (a keyboard can play both roles; a gamepad cannot).
    /// </summary>
    /// <returns>False if no seat is free or the device may not take a second one.</returns>
    public bool TryJoin(int device, bool mayTakeBoth)
    {
        if (IsFull) return false;
        if (!mayTakeBoth && SeatOf(device).HasValue) return false;
        if (!_cook.HasValue) _cook = device;
        else _driver = device;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Frees a seat held by the device (the Driver seat first if it holds both). False if it held none.</summary>
    public bool Leave(int device)
    {
        if (_driver == device) _driver = null;
        else if (_cook == device) _cook = null;
        else return false;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Swaps who sits in the Driver and Cook seats (a free seat moves too).</summary>
    public void Swap()
    {
        (_driver, _cook) = (_cook, _driver);
        Changed?.Invoke();
    }
}
