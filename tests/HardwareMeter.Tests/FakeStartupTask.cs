using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

/// <summary>Stands in for the Task Scheduler logon task.</summary>
internal sealed class FakeStartupTask : IStartupTask
{
    public bool Exists { get; private set; }

    /// <summary>The next create or remove fails, as Task Scheduler can.</summary>
    public bool Fail { get; set; }

    public void Create()
    {
        if (Fail)
            throw new InvalidOperationException("Task Scheduler refused.");
        Exists = true;
    }

    public void Remove()
    {
        if (Fail)
            throw new InvalidOperationException("Task Scheduler refused.");
        Exists = false;
    }
}
