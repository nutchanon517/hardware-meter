using HardwareMeter.Core.Logging;

namespace HardwareMeter.Tests;

public sealed class DailyFileLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "HardwareMeterTests", Guid.NewGuid().ToString("N"));
    private DateTimeOffset _now = new(2026, 12, 8, 14, 30, 0, TimeSpan.FromHours(7));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private DailyFileLog CreateLog() => new(_directory, () => _now);

    private string LogFile(string date) => Path.Combine(_directory, $"hardwaremeter-{date}.log");

    [Fact]
    public void An_error_is_written_to_the_file_for_today_with_its_exception()
    {
        var log = CreateLog();

        log.Error("PawnIO driver failed to load.", new InvalidOperationException("boom"));

        var text = File.ReadAllText(LogFile("2026-12-08"));
        Assert.Contains("PawnIO driver failed to load.", text);
        Assert.Contains("InvalidOperationException", text);
        Assert.Contains("boom", text);
        Assert.Contains("2026-12-08 14:30:00", text);
    }

    [Fact]
    public void Errors_on_the_same_day_are_appended_to_one_file()
    {
        var log = CreateLog();

        log.Error("first");
        _now = _now.AddHours(2);
        log.Error("second");

        var text = File.ReadAllText(LogFile("2026-12-08"));
        Assert.True(text.IndexOf("first", StringComparison.Ordinal) < text.IndexOf("second", StringComparison.Ordinal));
        Assert.Single(Directory.GetFiles(_directory));
    }

    [Fact]
    public void After_midnight_errors_go_to_a_new_file()
    {
        var log = CreateLog();
        log.Error("before midnight");

        _now = new DateTimeOffset(2026, 12, 9, 0, 5, 0, _now.Offset);
        log.Error("after midnight");

        Assert.DoesNotContain("after midnight", File.ReadAllText(LogFile("2026-12-08")));
        Assert.Contains("after midnight", File.ReadAllText(LogFile("2026-12-09")));
    }

    [Fact]
    public void Log_files_older_than_7_days_are_deleted_and_newer_ones_kept()
    {
        Directory.CreateDirectory(_directory);
        foreach (var date in new[] { "2026-11-29", "2026-11-30", "2026-12-01", "2026-12-07" })
            File.WriteAllText(LogFile(date), "old");
        var unrelated = Path.Combine(_directory, "notes.txt");
        File.WriteAllText(unrelated, "keep");

        CreateLog().Error("today");

        // Today is 2026-12-08: a file is deleted once its whole day is more than 7 days ago.
        Assert.False(File.Exists(LogFile("2026-11-29")));
        Assert.False(File.Exists(LogFile("2026-11-30")));
        Assert.True(File.Exists(LogFile("2026-12-01")));
        Assert.True(File.Exists(LogFile("2026-12-07")));
        Assert.True(File.Exists(unrelated));
    }

    [Fact]
    public void Old_files_are_deleted_when_the_day_changes_while_running()
    {
        var log = CreateLog();
        log.Error("day one");

        _now = _now.AddDays(8);
        log.Error("eight days later");

        Assert.False(File.Exists(LogFile("2026-12-08")));
        Assert.True(File.Exists(LogFile("2026-12-16")));
    }

    [Fact]
    public void Old_files_are_deleted_at_startup_even_when_nothing_is_logged()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(LogFile("2026-11-01"), "old");

        CreateLog();

        Assert.False(File.Exists(LogFile("2026-11-01")));
    }

    [Fact]
    public void A_log_that_cannot_be_written_does_not_throw()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_directory)!);
        File.WriteAllText(_directory, "a file where the log folder should be");
        try
        {
            var log = CreateLog();

            log.Error("nowhere to go");
        }
        finally
        {
            File.Delete(_directory);
        }
    }
}
