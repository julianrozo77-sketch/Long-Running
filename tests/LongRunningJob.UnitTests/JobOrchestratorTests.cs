using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Models;
using LongRunningJob.Infrastructure.Jobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LongRunningJob.UnitTests;

public class JobOrchestratorTests : IAsyncDisposable
{
    private readonly JobOrchestrator _orchestrator;

    public JobOrchestratorTests()
    {
        var options = Options.Create(new ProcessingOptions { ChannelCapacity = 10 });
        _orchestrator = new JobOrchestrator(options, NullLogger<JobOrchestrator>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _orchestrator.DisposeAsync();
    }

    [Fact]
    public void RegisterJob_AddsToActiveJobs()
    {
        using var cts = new CancellationTokenSource();
        var job = _orchestrator.RegisterJob("conn-1", cts.Token);

        Assert.NotNull(job);
        Assert.Equal("conn-1", job.ConnectionId);
        Assert.Equal(JobState.Pending, job.State);
        Assert.True(_orchestrator.HasActiveJob("conn-1"));
    }

    [Fact]
    public void RegisterJob_DuplicateConnection_ThrowsException()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);

        Assert.Throws<InvalidOperationException>(() =>
            _orchestrator.RegisterJob("conn-1", cts.Token));
    }

    [Fact]
    public void TryCancel_ExistingJob_ReturnsTrueAndCancelsToken()
    {
        using var cts = new CancellationTokenSource();
        var job = _orchestrator.RegisterJob("conn-1", cts.Token);

        var result = _orchestrator.TryCancel("conn-1");

        Assert.True(result);
        Assert.True(job.Cts.IsCancellationRequested);
    }

    [Fact]
    public void TryCancel_NonExistentConnection_ReturnsFalse()
    {
        var result = _orchestrator.TryCancel("non-existent");

        Assert.False(result);
    }

    [Fact]
    public void CompleteAndRemove_RemovesAndDisposesResources()
    {
        using var cts = new CancellationTokenSource();
        var job = _orchestrator.RegisterJob("conn-1", cts.Token);

        _orchestrator.CompleteAndRemove("conn-1");

        Assert.False(_orchestrator.HasActiveJob("conn-1"));
    }

    [Fact]
    public void CompleteAndRemove_AllowsReregistration()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);
        _orchestrator.CompleteAndRemove("conn-1");

        // Should not throw
        var newJob = _orchestrator.RegisterJob("conn-1", cts.Token);
        Assert.NotNull(newJob);
    }

    [Fact]
    public void GetJob_ExistingConnection_ReturnsJob()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);

        var job = _orchestrator.GetJob("conn-1");

        Assert.NotNull(job);
        Assert.Equal("conn-1", job.ConnectionId);
    }

    [Fact]
    public void GetJob_NonExistentConnection_ReturnsNull()
    {
        var job = _orchestrator.GetJob("non-existent");

        Assert.Null(job);
    }

    [Fact]
    public void UpdateJobWithResult_SetsStateToRunning()
    {
        using var cts = new CancellationTokenSource();
        _orchestrator.RegisterJob("conn-1", cts.Token);

        var result = new ProcessingResult("test/output", 11);
        _orchestrator.UpdateJobWithResult("conn-1", result);

        var job = _orchestrator.GetJob("conn-1");
        Assert.Equal(JobState.Running, job!.State);
    }

    [Fact]
    public async Task DisposeAsync_CancelsAllActiveJobs()
    {
        using var cts = new CancellationTokenSource();
        var job1 = _orchestrator.RegisterJob("conn-1", cts.Token);
        var job2 = _orchestrator.RegisterJob("conn-2", cts.Token);

        await _orchestrator.DisposeAsync();

        Assert.True(job1.Cts.IsCancellationRequested);
        Assert.True(job2.Cts.IsCancellationRequested);
    }

    [Fact]
    public async Task EnqueueAsync_WritesToChannel()
    {
        var request = new JobRequest("conn-1", "test input");
        await _orchestrator.EnqueueAsync(request, CancellationToken.None);

        var reader = _orchestrator.GetReader();
        var readRequest = await reader.ReadAsync(CancellationToken.None);

        Assert.Equal("conn-1", readRequest.ConnectionId);
        Assert.Equal("test input", readRequest.Input);
    }
}
