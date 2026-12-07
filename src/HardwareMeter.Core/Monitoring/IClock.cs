namespace HardwareMeter.Core.Monitoring;

/// <summary>Provides the 1-second tick and the current time.</summary>
public interface IClock
{
    DateTimeOffset Now { get; }

    /// <summary>Raised once per second. Handlers may run on any thread, one tick at a time.</summary>
    event EventHandler? Ticked;
}
