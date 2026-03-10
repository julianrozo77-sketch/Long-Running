namespace LongRunningJob.Core.Services;

/// <summary>
/// Abstracts the notification mechanism from the job processing worker.
/// Implemented by SignalR in the API layer, but the Worker doesn't know about SignalR.
/// This makes the Worker testable without mocking IHubContext.
/// </summary>
public interface IClientNotifier
{
    Task SendMetadataAsync(string connectionId, int totalLength, CancellationToken cancellationToken);
    Task SendCharacterAsync(string connectionId, char character, int index, CancellationToken cancellationToken);
    Task SendCompletedAsync(string connectionId, string jobId, CancellationToken cancellationToken);
    Task TrySendCancelledAsync(string connectionId, string jobId);
    Task TrySendFailedAsync(string connectionId, string jobId, string error);
}
