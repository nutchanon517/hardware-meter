using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

/// <summary>Stands in for the Tray icon's notifications, keeping what was shown.</summary>
internal sealed class RecordingNotifications : INotifications
{
    public List<(string Title, string Text)> Shown { get; } = [];

    public void Warn(string title, string text) => Shown.Add((title, text));
}
