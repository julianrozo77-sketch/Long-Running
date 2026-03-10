using LongRunningJob.Core.Configuration;
using LongRunningJob.Infrastructure.Jobs;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace LongRunningJob.UnitTests;

public class DelayStrategyTests
{
    [Fact]
    public async Task DelayAsync_UsesTimeProvider_NotRealTime()
    {
        var fakeTime = new FakeTimeProvider();
        var options = Options.Create(new ProcessingOptions
        {
            MinDelayMs = 1000,
            MaxDelayMs = 5000
        });
        var strategy = new RandomDelayStrategy(fakeTime, options);

        var task = strategy.DelayAsync(CancellationToken.None);

        // Should not complete immediately
        Assert.False(task.IsCompleted);

        // Advance time past max delay
        fakeTime.Advance(TimeSpan.FromSeconds(6));

        await task; // Should complete now
    }

    [Fact]
    public async Task DelayAsync_CancellationToken_ThrowsOperationCancelledException()
    {
        var fakeTime = new FakeTimeProvider();
        var options = Options.Create(new ProcessingOptions
        {
            MinDelayMs = 1000,
            MaxDelayMs = 5000
        });
        var strategy = new RandomDelayStrategy(fakeTime, options);
        using var cts = new CancellationTokenSource();

        var task = strategy.DelayAsync(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAsync<TaskCanceledException>(() => task);
    }
}
