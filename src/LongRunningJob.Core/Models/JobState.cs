namespace LongRunningJob.Core.Models;

public enum JobState
{
    Pending,
    Running,
    Completed,
    Cancelled,
    Failed
}
