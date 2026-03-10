using System.Collections.Concurrent;
using System.Threading.Channels;
using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Models;
using LongRunningJob.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LongRunningJob.Infrastructure.Jobs;

public class JobOrchestrator : IJobOrchestrator
{
    private readonly ConcurrentDictionary<string, JobContext> _activeJobs = new();
    private readonly Channel<JobRequest> _jobChannel;
    private readonly ILogger<JobOrchestrator> _logger;

    public JobOrchestrator(IOptions<ProcessingOptions> options, ILogger<JobOrchestrator> logger)
    {
        _logger = logger;
        _jobChannel = Channel.CreateBounded<JobRequest>(
            new BoundedChannelOptions(options.Value.ChannelCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            });
    }

    public JobContext RegisterJob(string connectionId, CancellationToken hostToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(hostToken);

        var job = new JobContext
        {
            Id = Guid.NewGuid().ToString("N"),
            ConnectionId = connectionId,
            Cts = cts,
            StartedAt = DateTimeOffset.UtcNow,
            State = JobState.Pending
        };

        if (!_activeJobs.TryAdd(connectionId, job))
        {
            cts.Dispose();
            throw new InvalidOperationException("An active job already exists for this connection.");
        }

        _logger.LogInformation("Job {JobId} registered for connection {ConnectionId}",
            job.Id, connectionId);

        return job;
    }

    public void UpdateJobWithResult(string connectionId, ProcessingResult result)
    {
        if (_activeJobs.TryGetValue(connectionId, out var job))
        {
            job.State = JobState.Running;
        }
    }

    public JobContext? GetJob(string connectionId)
    {
        _activeJobs.TryGetValue(connectionId, out var job);
        return job;
    }

    public bool HasActiveJob(string connectionId)
    {
        return _activeJobs.ContainsKey(connectionId);
    }

    public bool TryCancel(string connectionId)
    {
        if (_activeJobs.TryGetValue(connectionId, out var job))
        {
            try
            {
                job.Cts.Cancel();
                _logger.LogInformation("Cancellation requested for job {JobId}, connection {ConnectionId}",
                    job.Id, connectionId);
                return true;
            }
            catch (ObjectDisposedException)
            {
                // CTS already disposed — job already completed
                return false;
            }
        }

        return false;
    }

    public void CompleteAndRemove(string connectionId)
    {
        if (_activeJobs.TryRemove(connectionId, out var job))
        {
            _logger.LogInformation("Job {JobId} removed for connection {ConnectionId}. State: {State}",
                job.Id, connectionId, job.State);
            job.Cts.Dispose();
        }
    }

    public async ValueTask EnqueueAsync(JobRequest request, CancellationToken cancellationToken)
    {
        if (!_jobChannel.Writer.TryWrite(request))
        {
            _logger.LogWarning("Channel full, waiting for capacity. ConnectionId: {ConnectionId}",
                request.ConnectionId);
            await _jobChannel.Writer.WriteAsync(request, cancellationToken);
        }
    }

    public ChannelReader<JobRequest> GetReader() => _jobChannel.Reader;

    public ValueTask DisposeAsync()
    {
        _logger.LogInformation("Disposing JobOrchestrator. Cancelling {Count} active jobs.",
            _activeJobs.Count);

        foreach (var (connectionId, job) in _activeJobs)
        {
            try
            {
                job.Cts.Cancel();
                job.Cts.Dispose();
            }
            catch (ObjectDisposedException)
            {
                // Already disposed
            }
        }

        _activeJobs.Clear();
        _jobChannel.Writer.TryComplete();

        return ValueTask.CompletedTask;
    }
}
