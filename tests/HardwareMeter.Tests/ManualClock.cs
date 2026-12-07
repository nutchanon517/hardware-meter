using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Tests;

/// <summary>A Clock that only moves when a test calls <see cref="Tick"/>.</summary>
internal sealed class ManualClock : IClock
{
    public DateTimeOffset Now { get; private set; } = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    public event EventHandler? Ticked;

    /// <summary>Advances one second and raises the tick.</summary>
    public void Tick()
    {
        Now = Now.AddSeconds(1);
        Ticked?.Invoke(this, EventArgs.Empty);
    }
}
