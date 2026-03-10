using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Models;
using LongRunningJob.Core.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LongRunningJob.Infrastructure.Jobs;

public class JobProcessingWorker(
    IJobOrchestrator orchestrator,
    IStringProcessor processor,
    IClientNotifier notifier,
    IDelayStrategy delayStrategy,
    IOptions<ProcessingOptions> options,
    ILogger<JobProcessingWorker> logger) : BackgroundService
{
    private readonly SemaphoreSlim _semaphore = new(options.Value.MaxConcurrentJobs);
    private readonly List<Task> _activeTasks = [];
    private readonly Lock _taskLock = new();
    private readonly int _shutdownTimeoutSeconds = options.Value.ShutdownTimeoutSeconds;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "JobProcessingWorker started. MaxConcurrentJobs: {MaxConcurrent}, ChannelCapacity: {Capacity}",
            options.Value.MaxConcurrentJobs, options.Value.ChannelCapacity);

        try
        {
            await foreach (var request in orchestrator.GetReader().ReadAllAsync(stoppingToken))
            {
                await _semaphore.WaitAsync(stoppingToken);

                var task = Task.Run(async () =>
                {
                    try
                    {
                        await ProcessJobAsync(request);
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                }, stoppingToken);

                // Track active tasks for graceful shutdown
                lock (_taskLock) { _activeTasks.Add(task); }

                _ = task.ContinueWith(t =>
                {
                    lock (_taskLock) { _activeTasks.Remove(t); }
                }, TaskContinuationOptions.ExecuteSynchronously);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("JobProcessingWorker stopping — host shutdown requested.");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        Task[] snapshot;
        lock (_taskLock) { snapshot = [.. _activeTasks]; }

        if (snapshot.Length > 0)
        {
            logger.LogInformation("Waiting for {Count} active jobs to complete (timeout: {Timeout}s)...",
                snapshot.Length, _shutdownTimeoutSeconds);

            try
            {
                await Task.WhenAll(snapshot)
                    .WaitAsync(TimeSpan.FromSeconds(_shutdownTimeoutSeconds), cancellationToken);

                logger.LogInformation("All active jobs completed gracefully.");
            }
            catch (TimeoutException)
            {
                logger.LogWarning("Graceful shutdown timeout. {Count} jobs abandoned.", snapshot.Length);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Shutdown cancelled. {Count} jobs may be incomplete.", snapshot.Length);
            }
        }

        _semaphore.Dispose();
        await base.StopAsync(cancellationToken);
    }

    internal async Task ProcessJobAsync(JobRequest request)
    {
        var jobContext = orchestrator.GetJob(request.ConnectionId);
        if (jobContext is null)
        {
            logger.LogWarning("Job for connection {ConnectionId} not found — may have been cancelled before processing.",
                request.ConnectionId);
            return;
        }

        var token = jobContext.Cts.Token;

        try
        {
            // 1. Process string (business logic HERE, not in the Hub)
            var result = processor.Process(request.Input);
            orchestrator.UpdateJobWithResult(request.ConnectionId, result);

            logger.LogInformation("Job {JobId} processing started. Output length: {Length}",
                jobContext.Id, result.TotalLength);

            // 2. Send metadata to client
            await notifier.SendMetadataAsync(request.ConnectionId, result.TotalLength, token);

            // 3. Character emission loop
            for (int i = 0; i < result.OutputString.Length; i++)
            {
                token.ThrowIfCancellationRequested();

                await delayStrategy.DelayAsync(token);

                await notifier.SendCharacterAsync(
                    request.ConnectionId,
                    result.OutputString[i],
                    i,
                    token);

                jobContext.CharsEmitted = i + 1;
            }

            // 4. Completed successfully
            jobContext.State = JobState.Completed;
            await notifier.SendCompletedAsync(request.ConnectionId, jobContext.Id, token);

            var duration = DateTimeOffset.UtcNow - jobContext.StartedAt;
            logger.LogInformation("Job {JobId} completed. Duration: {Duration}, Chars: {Chars}",
                jobContext.Id, duration, jobContext.CharsEmitted);
        }
        catch (OperationCanceledException)
        {
            jobContext.State = JobState.Cancelled;
            await notifier.TrySendCancelledAsync(request.ConnectionId, jobContext.Id);

            logger.LogInformation("Job {JobId} cancelled after {Chars} chars.",
                jobContext.Id, jobContext.CharsEmitted);
        }
        catch (Exception ex)
        {
            jobContext.State = JobState.Failed;
            await notifier.TrySendFailedAsync(request.ConnectionId, jobContext.Id, "Processing failed.");

            logger.LogError(ex, "Job {JobId} failed after {Chars} chars.",
                jobContext.Id, jobContext.CharsEmitted);
        }
        finally
        {
            orchestrator.CompleteAndRemove(request.ConnectionId);
        }
    }
}
