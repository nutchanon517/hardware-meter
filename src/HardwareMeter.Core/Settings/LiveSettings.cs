namespace HardwareMeter.Core.Settings;

/// <summary>
/// The app's one current copy of the user's settings, loaded once at startup and shared by everything that reads
/// or changes them, so a change made in one place (the Tray icon's menu) is never undone by a save from another
/// (the Settings window) and every reader hears about it.
/// </summary>
public sealed class LiveSettings(ISettingsStore store)
{
    /// <summary>The settings as they are now, including any change that couldn't be saved.</summary>
    public AppSettings Current { get; private set; } = store.Load();

    /// <summary>Raised after <see cref="Current"/> changes, on the thread that changed it.</summary>
    public event EventHandler? Changed;

    /// <summary>Saves a change and then applies it. If the save throws, nothing changes and the exception propagates.</summary>
    public void Change(Func<AppSettings, AppSettings> change)
    {
        var changed = change(Current);
        store.Save(changed);
        Apply(changed);
    }

    /// <summary>
    /// Applies a change without saving it: it lasts until the app closes, or until a later
    /// <see cref="Change"/> saves it along with that change.
    /// </summary>
    public void ChangeUnsaved(Func<AppSettings, AppSettings> change) => Apply(change(Current));

    private void Apply(AppSettings changed)
    {
        if (changed == Current)
            return;
        Current = changed;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
