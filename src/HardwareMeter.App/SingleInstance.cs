using System.Runtime.InteropServices;

namespace HardwareMeter.App;

/// <summary>
/// Keeps one copy of the app running per Windows session: a named mutex marks the running copy, and a named
/// event lets a second launch ask it to show its Dashboard before the second launch exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    // The installer's AppMutex (installer\HardwareMeter.iss) uses this name to ask the user to close the app.
    private const string MutexName = @"Local\HardwareMeter.SingleInstance";
    private const string ShowDashboardEventName = @"Local\HardwareMeter.ShowDashboard";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showDashboard;
    private RegisteredWaitHandle? _wait;

    private SingleInstance(Mutex mutex, EventWaitHandle showDashboard)
    {
        _mutex = mutex;
        _showDashboard = showDashboard;
    }

    /// <summary>
    /// The guard when this is the only copy running; otherwise <c>null</c>, after asking the running copy to
    /// show its Dashboard unless <paramref name="signalRunningCopy"/> is false.
    /// </summary>
    public static SingleInstance? TryAcquire(bool signalRunningCopy)
    {
        // Created by whichever copy gets here first, so a signal sent before the first copy listens isn't lost.
        var showDashboard = new EventWaitHandle(false, EventResetMode.AutoReset, ShowDashboardEventName);
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (createdNew)
            return new SingleInstance(mutex, showDashboard);

        if (signalRunningCopy)
        {
            // This launch holds the foreground (the user just started it); Windows only lets the running copy
            // bring its Dashboard to the front if this launch passes that right on.
            _ = AllowSetForegroundWindow(AnyProcess);
            showDashboard.Set();
        }
        mutex.Dispose();
        showDashboard.Dispose();
        return null;
    }

    /// <summary>Calls <paramref name="showDashboard"/>, on a thread-pool thread, each time another launch asks.</summary>
    public void ListenForShowDashboard(Action showDashboard) =>
        _wait = ThreadPool.RegisterWaitForSingleObject(
            _showDashboard, (_, _) => showDashboard(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _wait?.Unregister(null);
        _showDashboard.Dispose();
        // Released on the thread that took it (the UI thread), so the next launch doesn't see it abandoned.
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    private const int AnyProcess = -1; // ASFW_ANY

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
