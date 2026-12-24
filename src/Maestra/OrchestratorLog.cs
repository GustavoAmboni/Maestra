using Microsoft.Extensions.Logging;

namespace Maestra;

sealed class OrchestratorLog(ILogger logger)
{
    public void CueFailed(string route, string code, Exception? exception) =>
        Write(code == MaestraErrorCodes.Internal ? LogLevel.Error : LogLevel.Warning, exception, "Cue '{Route}' failed with {Code}.", route, code);

    public void ResponseTooLarge(string route) =>
        Write(LogLevel.Error, null, "The response from cue '{Route}' is too large.", route);

    public void RouteNotFound(string route) =>
        Write(LogLevel.Warning, null, "No cue matches route '{Route}'.", route);

    public void RequestRejected(string reason) =>
        Write(LogLevel.Warning, null, "Rejected a request: {Reason}", reason);

    void Write(LogLevel level, Exception? exception, string message, params object?[] values)
    {
        try
        {
            logger.Log(level, exception, message, values);
        }
        catch (Exception)
        {
        }
    }
}
