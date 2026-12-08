namespace HardwareMeter.Core.Settings;

/// <summary>Where the user's settings are kept between launches.</summary>
public interface ISettingsStore
{
    /// <summary>The saved settings, or the defaults when none were saved or they can't be read.</summary>
    AppSettings Load();

    void Save(AppSettings settings);
}
