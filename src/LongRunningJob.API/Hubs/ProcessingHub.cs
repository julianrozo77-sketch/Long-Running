using LongRunningJob.Core.Models;
using LongRunningJob.Core.Services;
using LongRunningJob.Core.Validation;
using Microsoft.AspNetCore.SignalR;

namespace LongRunningJob.API.Hubs;

public class ProcessingHub(
    IJobOrchestrator orchestrator,
    IInputValidator validator,
    ILogger<ProcessingHub> logger) : Hub
{
    public async Task<object> StartProcessing(string input)
    {
        var connectionId = Context.ConnectionId;

        // Validate input
        var (isValid, errorMessage) = validator.Validate(input);
        if (!isValid)
        {
            throw new HubException(errorMessage ?? "Invalid input.");
        }

        // Check for existing active job
        if (orchestrator.HasActiveJob(connectionId))
        {
            throw new HubException("A processing job is already active for this connection.");
        }

        // Register job (Pending state) with linked cancellation token
        var jobContext = orchestrator.RegisterJob(connectionId, Context.ConnectionAborted);

        try
        {
            // Enqueue for background processing — Hub returns immediately
            await orchestrator.EnqueueAsync(
                new JobRequest(connectionId, input),
                Context.ConnectionAborted);
        }
        catch
        {
            // Cleanup orphaned job if enqueue fails (e.g., client disconnected, channel full + cancelled)
            orchestrator.CompleteAndRemove(connectionId);
            throw;
        }

        logger.LogInformation("Job {JobId} started by connection {ConnectionId}. Input length: {Length}",
            jobContext.Id, connectionId, input.Length);

        return new { jobId = jobContext.Id };
    }

    public Task CancelProcessing()
    {
        var connectionId = Context.ConnectionId;
        var cancelled = orchestrator.TryCancel(connectionId);

        if (cancelled)
        {
            logger.LogInformation("Cancel requested by connection {ConnectionId}", connectionId);
        }
        else
        {
            logger.LogDebug("Cancel requested but no active job for connection {ConnectionId}", connectionId);
        }

        return Task.CompletedTask;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connectionId = Context.ConnectionId;
        var hadJob = orchestrator.HasActiveJob(connectionId);

        if (hadJob)
        {
            orchestrator.TryCancel(connectionId);
            logger.LogInformation("Connection {ConnectionId} disconnected with active job. Cancellation triggered.",
                connectionId);
        }
        else
        {
            logger.LogDebug("Connection {ConnectionId} disconnected.", connectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
