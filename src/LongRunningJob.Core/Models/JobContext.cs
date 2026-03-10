namespace LongRunningJob.Core.Models;

public class JobContext
{
    public required string Id { get; init; }
    public required string ConnectionId { get; init; }
    public required CancellationTokenSource Cts { get; init; }
    public required DateTimeOffset StartedAt { get; init; }

    public JobState State { get; set; } = JobState.Pending;
    public int CharsEmitted { get; set; }
}
