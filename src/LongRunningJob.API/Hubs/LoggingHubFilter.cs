using Microsoft.AspNetCore.SignalR;

namespace LongRunningJob.API.Hubs;

public class LoggingHubFilter(ILogger<LoggingHubFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var connectionId = invocationContext.Context.ConnectionId;
        var method = invocationContext.HubMethodName;

        logger.LogDebug("Hub invocation: {Method} from {ConnectionId}", method, connectionId);

        try
        {
            var result = await next(invocationContext);
            logger.LogDebug("Hub invocation {Method} completed for {ConnectionId}", method, connectionId);
            return result;
        }
        catch (HubException)
        {
            // HubExceptions are expected (validation, duplicate job) — rethrow as-is
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Hub method {Method} failed for {ConnectionId}", method, connectionId);
            throw new HubException("An error occurred processing your request.");
        }
    }
}
