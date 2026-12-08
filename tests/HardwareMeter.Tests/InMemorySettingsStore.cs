using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

/// <summary>A Settings store kept in memory, standing in for the JSON file.</summary>
internal sealed class InMemorySettingsStore(AppSettings? saved = null) : ISettingsStore
{
    public AppSettings? Saved { get; private set; } = saved;

    /// <summary>The next save fails, as a full or locked disk can.</summary>
    public bool FailSave { get; set; }

    public AppSettings Load() => Saved ?? new AppSettings();

    public void Save(AppSettings settings)
    {
        if (FailSave)
            throw new IOException("The disk is full.");
        Saved = settings;
    }
}
