using Microsoft.Extensions.Logging;

namespace Maestra;

sealed class OrchestratorLog(ILogger logger, TimeProvider time)
{
    const int MaxRememberedFailures = 64;

    static readonly TimeSpan RepeatWindow = TimeSpan.FromSeconds(1);
    static readonly TimeSpan SlowCall = TimeSpan.FromMilliseconds(250);

    readonly Dictionary<Failure, (long LoggedAt, int Skipped)> remembered = new();

    public long Now => time.GetTimestamp();

    public void CueFailed(string route, string code, Exception? exception) =>
        WriteFailure(
            code == MaestraErrorCodes.Internal ? LogLevel.Error : LogLevel.Warning,
            new Failure("Cue '{Route}' failed with {Code}.", route, code, exception?.GetType(), exception?.Message),
            exception,
            route,
            code);

    public void ResponseTooLarge(string route) =>
        WriteFailure(LogLevel.Error, new Failure("The response from cue '{Route}' is too large.", route), null, route);

    public void RouteNotFound(string route) =>
        WriteFailure(LogLevel.Warning, new Failure("No cue matches route '{Route}'.", route), null, route);

    public void RequestRejected(string reason) =>
        WriteFailure(LogLevel.Warning, new Failure("Rejected a request: {Reason}", reason), null, reason);

    public void CueFinished(string route, long started)
    {
        var elapsed = time.GetElapsedTime(started);
        if (elapsed < SlowCall) return;
        try
        {
            logger.LogInformation("Cue '{Route}' took {Milliseconds} ms.", route, (long)elapsed.TotalMilliseconds);
        }
        catch (Exception)
        {
        }
    }

    void WriteFailure(LogLevel level, Failure failure, Exception? exception, params object?[] values)
    {
        try
        {
            if (!logger.IsEnabled(level) || IsRepeat(failure, out var skipped)) return;
            if (skipped == 0) logger.Log(level, exception, failure.Message, values);
            else logger.Log(level, exception, failure.Message + " Repeats not logged: {Skipped}.", [.. values, skipped]);
        }
        catch (Exception)
        {
        }
    }

    bool IsRepeat(Failure failure, out int skipped)
    {
        lock (remembered)
        {
            var now = time.GetTimestamp();
            var known = remembered.TryGetValue(failure, out var last);
            skipped = last.Skipped;
            if (known && time.GetElapsedTime(last.LoggedAt, now) < RepeatWindow)
            {
                remembered[failure] = (last.LoggedAt, skipped + 1);
                return true;
            }
            if (!known && remembered.Count == MaxRememberedFailures) remembered.Clear();
            remembered[failure] = (now, 0);
            return false;
        }
    }

    readonly record struct Failure(string Message, string Subject, string? Code = null, Type? Exception = null, string? Detail = null);
}
