namespace HardwareMeter.Core.Monitoring;

/// <summary>Why a Metric has no Reading value.</summary>
public enum Unavailability
{
    /// <summary>No Sensor matches the Metric on this PC.</summary>
    NoSensor,

    /// <summary>The Sensor exists but reported no value.</summary>
    NoValue,

    /// <summary>The PawnIO driver, which the Metric's Sensors need, is not installed.</summary>
    PawnIoNotInstalled,

    /// <summary>
    /// PawnIO is installed, but a Sensor that needs it has no value. Inferred: LibreHardwareMonitorLib
    /// raises no error when the driver fails to load (prototype/FINDINGS.md).
    /// </summary>
    PawnIoFailedToLoad,

    /// <summary>Reading the Sensor source threw.</summary>
    ReadFailed,
}

/// <summary>The user-facing text for each <see cref="Unavailability"/>.</summary>
public static class UnavailabilityText
{
    /// <summary>The reason as shown to the user, for example in a tooltip.</summary>
    public static string Describe(this Unavailability reason) => reason switch
    {
        Unavailability.NoSensor => "No sensor found",
        Unavailability.NoValue => "Sensor reported no value",
        Unavailability.PawnIoNotInstalled => "PawnIO driver not installed",
        Unavailability.PawnIoFailedToLoad => "PawnIO driver failed to load",
        Unavailability.ReadFailed => "Could not read sensors",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };
}
