using System.Globalization;

namespace HardwareMeter.Core.Logging;

/// <summary>
/// Writes errors to one file per day, <c>hardwaremeter-yyyy-MM-dd.log</c>, and deletes this log's files
/// whose day ended more than <see cref="RetainedDays"/> days ago: at startup and on the first write of each
/// day. Safe to call from any thread; never throws.
/// </summary>
public sealed class DailyFileLog : IErrorLog
{
    public const int RetainedDays = 7;

    private const string Prefix = "hardwaremeter-";
    private const string Extension = ".log";
    private const string DateFormat = "yyyy-MM-dd";

    private readonly string _directory;
    private readonly Func<DateTimeOffset> _now;
    private readonly Lock _lock = new();
    private DateOnly? _cleanedOn;

    public DailyFileLog(string directory, Func<DateTimeOffset> now)
    {
        _directory = directory;
        _now = now;
        lock (_lock)
            CleanUpOncePerDay(Today(_now()));
    }

    /// <summary>The default folder: %LOCALAPPDATA%\HardwareMeter\logs.</summary>
    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HardwareMeter", "logs");

    public void Error(string message, Exception? exception = null)
    {
        var now = _now();
        var today = Today(now);
        var entry = $"{now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)} ERROR {message}"
                    + (exception is null ? "" : Environment.NewLine + exception)
                    + Environment.NewLine;

        lock (_lock)
        {
            CleanUpOncePerDay(today);
            try
            {
                Directory.CreateDirectory(_directory);
                File.AppendAllText(Path.Combine(_directory, FileName(today)), entry);
            }
            catch (Exception)
            {
                // Logging is best effort: there is nowhere left to report a failure to log.
            }
        }
    }

    private static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(now.DateTime);

    private void CleanUpOncePerDay(DateOnly today)
    {
        if (_cleanedOn == today)
            return;
        _cleanedOn = today;
        try
        {
            if (Directory.Exists(_directory))
                DeleteExpired(today);
        }
        catch (Exception)
        {
            // Best effort, like writing: try again tomorrow.
        }
    }

    private static string FileName(DateOnly date) =>
        Prefix + date.ToString(DateFormat, CultureInfo.InvariantCulture) + Extension;

    private void DeleteExpired(DateOnly today)
    {
        var oldestKept = today.AddDays(-RetainedDays);
        foreach (var path in Directory.EnumerateFiles(_directory, Prefix + "*" + Extension))
        {
            var datePart = Path.GetFileNameWithoutExtension(path)[Prefix.Length..];
            if (!DateOnly.TryParseExact(datePart, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                continue;
            if (date >= oldestKept)
                continue;
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // Locked or already gone: try again tomorrow.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
