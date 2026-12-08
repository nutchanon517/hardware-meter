using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.App;

/// <summary>
/// The Start-with-Windows logon task in Task Scheduler, created and removed with schtasks.exe. It runs the app
/// with highest privileges at this user's logon, so the elevated app starts without a UAC prompt (ADR-0002),
/// and passes <see cref="StartupArgument"/> so the app starts in the tray.
/// </summary>
internal sealed class ScheduledStartupTask : IStartupTask
{
    /// <summary>The task's name; the uninstaller removes the task by this name.</summary>
    public const string TaskName = "HardwareMeter";

    /// <summary>Tells the app it was started at logon: start in the tray, without the Dashboard.</summary>
    public const string StartupArgument = "--startup";

    public void Create()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("The app's path is unknown.");
        var xml = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"HardwareMeter-task-{Guid.NewGuid():N}.xml");
        try
        {
            // schtasks reads task XML as UTF-16.
            System.IO.File.WriteAllText(xml, TaskXml(exe, WindowsIdentity.GetCurrent().Name), System.Text.Encoding.Unicode);
            RunOrThrow("/Create", "/TN", TaskName, "/XML", xml, "/F");
        }
        finally
        {
            System.IO.File.Delete(xml);
        }
    }

    public void Remove()
    {
        if (Exists())
            RunOrThrow("/Delete", "/TN", TaskName, "/F");
    }

    private static bool Exists() => Run("/Query", "/TN", TaskName).ExitCode == 0;

    private static void RunOrThrow(params string[] arguments)
    {
        var (exitCode, output) = Run(arguments);
        if (exitCode != 0)
            throw new InvalidOperationException($"schtasks {arguments[0]} failed ({exitCode}): {output.Trim()}");
    }

    private static (int ExitCode, string Output) Run(params string[] arguments)
    {
        var start = new ProcessStartInfo("schtasks.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("schtasks.exe didn't start.");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    // Task Scheduler's defaults would stop the app after 3 days, not start it on battery and run it at below
    // normal priority (7); these override all three. InteractiveToken runs it in the user's own session, so
    // the Tray icon appears.
    private static string TaskXml(string exe, string user)
    {
        string Escape(string text) => SecurityElement.Escape(text);
        return $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo>
                <Description>Starts Hardware Meter in the tray at logon.</Description>
              </RegistrationInfo>
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{Escape(user)}</UserId>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{Escape(user)}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <Priority>4</Priority>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <AllowHardTerminate>true</AllowHardTerminate>
                <StartWhenAvailable>false</StartWhenAvailable>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{Escape(exe)}</Command>
                  <Arguments>{StartupArgument}</Arguments>
                </Exec>
              </Actions>
            </Task>
            """;
    }
}
