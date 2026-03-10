namespace LongRunningJob.Core.Services;

public interface IDelayStrategy
{
    Task DelayAsync(CancellationToken cancellationToken);
}
