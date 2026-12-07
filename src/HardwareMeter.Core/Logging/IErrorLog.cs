namespace HardwareMeter.Core.Logging;

/// <summary>Where errors go. Writing must never throw: a broken log must not stop monitoring.</summary>
public interface IErrorLog
{
    void Error(string message, Exception? exception = null);
}
