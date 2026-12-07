using HardwareMeter.Core.Logging;

namespace HardwareMeter.Tests;

/// <summary>An error log that keeps what was written, for asserting on.</summary>
internal sealed class RecordingErrorLog : IErrorLog
{
    public List<(string Message, Exception? Exception)> Errors { get; } = [];

    public void Error(string message, Exception? exception = null) => Errors.Add((message, exception));
}
