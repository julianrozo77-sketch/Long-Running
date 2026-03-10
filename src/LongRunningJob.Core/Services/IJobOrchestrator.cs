using LongRunningJob.Core.Models;

namespace LongRunningJob.Core.Services;

public interface IJobOrchestrator : IAsyncDisposable
{
    JobContext RegisterJob(string connectionId, CancellationToken hostToken);
    void UpdateJobWithResult(string connectionId, ProcessingResult result);
    JobContext? GetJob(string connectionId);
    bool HasActiveJob(string connectionId);
    bool TryCancel(string connectionId);
    void CompleteAndRemove(string connectionId);

    ValueTask EnqueueAsync(JobRequest request, CancellationToken cancellationToken);
    ChannelReader<JobRequest> GetReader();
}
