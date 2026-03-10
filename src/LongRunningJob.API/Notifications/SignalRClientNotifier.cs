using LongRunningJob.API.Hubs;
using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace LongRunningJob.API.Notifications;

public class SignalRClientNotifier(
    IHubContext<ProcessingHub> hubContext,
    IOptions<ProcessingOptions> options,
    ILogger<SignalRClientNotifier> logger) : IClientNotifier
{
    private readonly int _emitTimeoutSeconds = options.Value.EmitTimeoutSeconds;

    public async Task SendMetadataAsync(string connectionId, int totalLength, CancellationToken cancellationToken)
    {
        await EmitWithTimeout(connectionId, "ReceiveMetadata",
            new { totalLength }, cancellationToken);
    }

    public async Task SendCharacterAsync(string connectionId, char character, int index, CancellationToken cancellationToken)
    {
        await EmitWithTimeout(connectionId, "ReceiveCharacter",
            new { character = character.ToString(), index }, cancellationToken);
    }

    public async Task SendCompletedAsync(string connectionId, string jobId, CancellationToken cancellationToken)
    {
        await EmitWithTimeout(connectionId, "ProcessingCompleted",
            new { jobId }, cancellationToken);
    }

    public async Task TrySendCancelledAsync(string connectionId, string jobId)
    {
        await TryEmit(connectionId, "ProcessingCancelled", new { jobId });
    }

    public async Task TrySendFailedAsync(string connectionId, string jobId, string error)
    {
        await TryEmit(connectionId, "ProcessingFailed", new { jobId, error });
    }

    private async Task EmitWithTimeout(string connectionId, string method, object arg, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_emitTimeoutSeconds));

        await hubContext.Clients.Client(connectionId)
            .SendAsync(method, arg, timeoutCts.Token);
    }

    private async Task TryEmit(string connectionId, string method, object arg)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_emitTimeoutSeconds));
            await hubContext.Clients.Client(connectionId)
                .SendAsync(method, arg, cts.Token);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Best-effort emit {Method} failed for {ConnectionId}. Client may be disconnected.",
                method, connectionId);
        }
    }
}
