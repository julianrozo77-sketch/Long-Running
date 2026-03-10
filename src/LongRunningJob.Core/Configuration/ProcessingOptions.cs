namespace LongRunningJob.Core.Configuration;

public class ProcessingOptions
{
    public const string SectionName = "Processing";

    public int MaxInputLength { get; init; } = 10_000;
    public int MinDelayMs { get; init; } = 1_000;
    public int MaxDelayMs { get; init; } = 5_000;
    public int MaxConcurrentJobs { get; init; } = 10;
    public int EmitTimeoutSeconds { get; init; } = 30;
    public int ChannelCapacity { get; init; } = 20;
    public int ShutdownTimeoutSeconds { get; init; } = 30;
}
