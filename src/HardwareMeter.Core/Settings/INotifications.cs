namespace HardwareMeter.Core.Settings;

/// <summary>Notifications shown from the Tray icon, for problems the user should hear about while no window is open.</summary>
public interface INotifications
{
    /// <summary>Shows a warning with a short title and a sentence or two saying what to do.</summary>
    void Warn(string title, string text);
}
