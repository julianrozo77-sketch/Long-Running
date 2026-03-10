using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Models;
using LongRunningJob.Core.Services;
using LongRunningJob.Infrastructure.Jobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace LongRunningJob.UnitTests;

public class JobProcessingWorkerTests
{
    private readonly IJobOrchestrator _orchestrator;
    private readonly IStringProcessor _processor;
    private readonly IClientNotifier _notifier;
    private readonly IDelayStrategy _delayStrategy;
    private readonly IOptions<ProcessingOptions> _options;
    private readonly JobProcessingWorker _worker;

    public JobProcessingWorkerTests()
    {
        _orchestrator = Substitute.For<IJobOrchestrator>();
        _processor = Substitute.For<IStringProcessor>();
        _notifier = Substitute.For<IClientNotifier>();
        _delayStrategy = Substitute.For<IDelayStrategy>();
        _options = Options.Create(new ProcessingOptions());

        // Delay strategy completes immediately in tests
        _delayStrategy.DelayAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        _worker = new JobProcessingWorker(
            _orchestrator, _processor, _notifier, _delayStrategy,
            _options, NullLogger<JobProcessingWorker>.Instance);
    }

    private JobContext CreateJobContext(string connectionId, CancellationTokenSource? cts = null)
    {
        return new JobContext
        {
            Id = "job-1",
            ConnectionId = connectionId,
            Cts = cts ?? new CancellationTokenSource(),
            StartedAt = DateTimeOffset.UtcNow,
            State = JobState.Pending
        };
    }

    [Fact]
    public async Task ProcessJob_HappyPath_EmitsAllCharsAndCompletes()
    {
        var jobContext = CreateJobContext("conn-1");
        var result = new ProcessingResult("ab/YWI=", 7);

        _orchestrator.GetJob("conn-1").Returns(jobContext);
        _processor.Process("ab").Returns(result);

        await _worker.ProcessJobAsync(new JobRequest("conn-1", "ab"));

        // Verify metadata sent
        await _notifier.Received(1).SendMetadataAsync("conn-1", 7, Arg.Any<CancellationToken>());

        // Verify all 7 characters sent
        await _notifier.Received(7).SendCharacterAsync(
            "conn-1", Arg.Any<char>(), Arg.Any<int>(), Arg.Any<CancellationToken>());

        // Verify completed
        await _notifier.Received(1).SendCompletedAsync("conn-1", "job-1", Arg.Any<CancellationToken>());

        // Verify cleanup
        _orchestrator.Received(1).CompleteAndRemove("conn-1");
    }

    [Fact]
    public async Task ProcessJob_Cancellation_StopsAndNotifies()
    {
        var cts = new CancellationTokenSource();
        var jobContext = CreateJobContext("conn-1", cts);
        var result = new ProcessingResult("abcdefg", 7);

        _orchestrator.GetJob("conn-1").Returns(jobContext);
        _processor.Process("test").Returns(result);

        // Cancel after 2 chars
        var callCount = 0;
        _notifier.SendCharacterAsync(Arg.Any<string>(), Arg.Any<char>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ =>
            {
                callCount++;
                if (callCount >= 2) cts.Cancel();
            });

        await _worker.ProcessJobAsync(new JobRequest("conn-1", "test"));

        // Should have sent cancelled notification
        await _notifier.Received(1).TrySendCancelledAsync("conn-1", "job-1");

        // Verify cleanup
        _orchestrator.Received(1).CompleteAndRemove("conn-1");

        // State should be cancelled
        Assert.Equal(JobState.Cancelled, jobContext.State);
    }

    [Fact]
    public async Task ProcessJob_ProcessorThrows_EmitsFailedAndCleansUp()
    {
        var jobContext = CreateJobContext("conn-1");

        _orchestrator.GetJob("conn-1").Returns(jobContext);
        _processor.Process("bad input").Throws(new InvalidOperationException("parse error"));

        await _worker.ProcessJobAsync(new JobRequest("conn-1", "bad input"));

        await _notifier.Received(1).TrySendFailedAsync("conn-1", "job-1", "Processing failed.");
        _orchestrator.Received(1).CompleteAndRemove("conn-1");
        Assert.Equal(JobState.Failed, jobContext.State);
    }

    [Fact]
    public async Task ProcessJob_JobCancelledBeforeProcessing_Skips()
    {
        _orchestrator.GetJob("conn-1").Returns((JobContext?)null);

        await _worker.ProcessJobAsync(new JobRequest("conn-1", "test"));

        // Nothing should be called
        _processor.DidNotReceive().Process(Arg.Any<string>());
        await _notifier.DidNotReceive().SendMetadataAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessJob_EmitTimeout_TreatedAsCancellation()
    {
        var jobContext = CreateJobContext("conn-1");
        var result = new ProcessingResult("abcde", 5);

        _orchestrator.GetJob("conn-1").Returns(jobContext);
        _processor.Process("test").Returns(result);

        // Third emit throws OperationCanceledException (timeout)
        var callCount = 0;
        _notifier.SendCharacterAsync(Arg.Any<string>(), Arg.Any<char>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                callCount++;
                if (callCount >= 3) throw new OperationCanceledException("Timeout");
                return Task.CompletedTask;
            });

        await _worker.ProcessJobAsync(new JobRequest("conn-1", "test"));

        // Should be treated as cancellation
        await _notifier.Received(1).TrySendCancelledAsync("conn-1", "job-1");
        _orchestrator.Received(1).CompleteAndRemove("conn-1");
    }
}
