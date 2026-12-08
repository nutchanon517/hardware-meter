namespace HardwareMeter.Core.Settings;

/// <summary>
/// The Start-with-Windows logon task: runs the app at logon with highest privileges, so there is no UAC prompt
/// (ADR-0002). Both calls throw when Task Scheduler refuses.
/// </summary>
public interface IStartupTask
{
    void Create();

    void Remove();
}
