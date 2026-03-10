using LongRunningJob.Core.Models;

namespace LongRunningJob.Core.Services;

public interface IStringProcessor
{
    ProcessingResult Process(string input);
}
