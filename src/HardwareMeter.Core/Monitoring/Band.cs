namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// How high a Reading is against its Metric's Thresholds. The Dashboard, the Overlay and the Tray icon all show the
/// same Band for the same Reading.
/// </summary>
public enum Band
{
    /// <summary>The Reading has no value.</summary>
    Unavailable,

    /// <summary>Below the Warm Threshold.</summary>
    Normal,

    /// <summary>At or above the Warm Threshold, below the Hot one.</summary>
    Warm,

    /// <summary>At or above the Hot Threshold.</summary>
    Hot,
}
