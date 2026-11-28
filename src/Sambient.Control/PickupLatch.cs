namespace Sambient.Control;

/// <summary>
/// Knob latch / pickup for one MIDI CC binding (the device's "Latch ON": the physical knob does not change the parameter until
/// its position reaches the stored value). Values are in CC units 0..127. Pure state machine, no allocation, no locks: owned
/// and used by one thread (the MIDI thread).
///
/// After <see cref="Reset"/> (layer change, palette load) the latch is "waiting": incoming values are ignored until one comes
/// within <see cref="Tolerance"/> of the current parameter value, or until the knob has crossed it (the previous and the
/// new incoming value lie on opposite sides). From then on it is picked up and every value passes (until the next Reset).
/// </summary>
public struct PickupLatch
{
    /// <summary>A CC within this distance of the stored value counts as reached (the device-like +-1 tolerance).</summary>
    public const double Tolerance = 1.0;

    private bool _pickedUp;
    private bool _hasLast;
    private double _last;
    private double _target;

    /// <summary>True once the knob has reached the stored value.</summary>
    public readonly bool IsPickedUp => _pickedUp;

    /// <summary>True while the controller position is known but not yet picked up.</summary>
    public readonly bool IsWaiting => !_pickedUp && _hasLast;

    /// <summary>Last incoming controller position (0..127); NaN before the first CC after a reset.</summary>
    public readonly double ControllerPosition => _hasLast ? _last : double.NaN;

    /// <summary>Direction the knob has to be turned to reach the stored value: +1 up, -1 down, 0 when picked up / unknown.</summary>
    public readonly int WaitingDirection => IsWaiting ? (_target > _last ? 1 : -1) : 0;

    /// <summary>Forgets the pickup: the next CC has to find the stored value again.</summary>
    public void Reset() { _pickedUp = false; _hasLast = false; _last = 0; _target = 0; }

    /// <summary>
    /// Feeds one incoming CC value. <paramref name="current"/> is the stored (base) parameter value in the same 0..127 units.
    /// Returns true when the value may be applied to the parameter.
    /// </summary>
    public bool Process(double incoming, double current)
    {
        _target = current;
        if (_pickedUp) { _last = incoming; _hasLast = true; return true; }
        bool reached = Math.Abs(incoming - current) <= Tolerance
                       || (_hasLast && (_last - current) * (incoming - current) < 0);
        _last = incoming; _hasLast = true;
        if (reached) { _pickedUp = true; return true; }
        return false;
    }
}
