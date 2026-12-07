namespace HardwareMeter.Core.Monitoring;

/// <summary>The production Clock: ticks every second on a thread-pool thread.</summary>
public sealed class TimerClock : IClock, IDisposable
{
    private readonly PeriodicTimer _timer = new(TimeSpan.FromSeconds(1));
    private readonly CancellationTokenSource _stop = new();
    private Task _running = Task.CompletedTask;

    public DateTimeOffset Now => DateTimeOffset.Now;

    public event EventHandler? Ticked;

    /// <summary>Starts ticking. Ticks never overlap: a slow tick delays the next one.</summary>
    public void Start() => _running = Task.Run(RunAsync);

    private async Task RunAsync()
    {
        RaiseTicked();
        try
        {
            while (await _timer.WaitForNextTickAsync(_stop.Token))
                RaiseTicked();
        }
        catch (OperationCanceledException)
        {
        }
    }

    // One failing tick must not stop the Clock. Error logging arrives with #5.
    private void RaiseTicked()
    {
        try
        {
            Ticked?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.TraceError($"Tick failed: {e}");
        }
    }

    /// <summary>Stops ticking and waits briefly for a tick in progress, so callers can release what it uses.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        _running.Wait(TimeSpan.FromSeconds(2));
        _timer.Dispose();
        _stop.Dispose();
    }
}
