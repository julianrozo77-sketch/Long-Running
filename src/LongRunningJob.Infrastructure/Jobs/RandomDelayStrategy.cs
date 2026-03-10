using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Services;
using Microsoft.Extensions.Options;

namespace LongRunningJob.Infrastructure.Jobs;

public class RandomDelayStrategy(
    TimeProvider timeProvider,
    IOptions<ProcessingOptions> options) : IDelayStrategy
{
    private readonly int _minDelayMs = options.Value.MinDelayMs;
    private readonly int _maxDelayMs = options.Value.MaxDelayMs;

    public async Task DelayAsync(CancellationToken cancellationToken)
    {
        var delayMs = Random.Shared.Next(_minDelayMs, _maxDelayMs + 1);
        await Task.Delay(TimeSpan.FromMilliseconds(delayMs), timeProvider, cancellationToken);
    }
}
