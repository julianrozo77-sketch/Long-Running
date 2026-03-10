using LongRunningJob.Core.Configuration;
using LongRunningJob.Infrastructure.Jobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LongRunningJob.UnitTests;

public class JobOrchestratorConcurrencyTests : IAsyncDisposable
{
    private readonly JobOrchestrator _orchestrator;

    public JobOrchestratorConcurrencyTests()
    {
        var options = Options.Create(new ProcessingOptions { ChannelCapacity = 10 });
        _orchestrator = new JobOrchestrator(options, NullLogger<JobOrchestrator>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _orchestrator.DisposeAsync();
    }

    [Fact]
    public async Task ConcurrentRegister_SameConnection_OnlyOneSucceeds()
    {
        using var cts = new CancellationTokenSource();
        var successCount = 0;
        var failCount = 0;

        var tasks = Enumerable.Range(0, 10).Select(_ => Task.Run(() =>
        {
            try
            {
                _orchestrator.RegisterJob("conn-race", cts.Token);
                Interlocked.Increment(ref successCount);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref failCount);
            }
        }));

        await Task.WhenAll(tasks);

        Assert.Equal(1, successCount);
        Assert.Equal(9, failCount);
    }

    [Fact]
    public async Task CancelDuringComplete_NoException()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);

        // Simulate concurrent cancel and complete
        var cancelTask = Task.Run(() => _orchestrator.TryCancel("conn-1"));
        var completeTask = Task.Run(() => _orchestrator.CompleteAndRemove("conn-1"));

        // Neither should throw
        await Task.WhenAll(cancelTask, completeTask);

        // Job should be cleaned up regardless of who won
        Assert.False(_orchestrator.HasActiveJob("conn-1"));
    }

    [Fact]
    public async Task RegisterAfterCancel_Succeeds()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);
        _orchestrator.TryCancel("conn-1");
        _orchestrator.CompleteAndRemove("conn-1");

        // Should succeed immediately
        var newJob = _orchestrator.RegisterJob("conn-1", cts.Token);
        Assert.NotNull(newJob);
        Assert.True(_orchestrator.HasActiveJob("conn-1"));
    }
}
