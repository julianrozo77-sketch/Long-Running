using LongRunningJob.Core.Models;

namespace LongRunningJob.Core.Services;

public class StringProcessor : IStringProcessor
{
    public ProcessingResult Process(string input)
    {
        ArgumentException.ThrowIfNullOrEmpty(input);

        var charCounts = input
            .GroupBy(c => c)
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key}{g.Count()}");

        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(input));
        var output = string.Join("", charCounts) + "/" + base64;

        return new ProcessingResult(output, output.Length);
    }
}
