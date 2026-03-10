using LongRunningJob.Core.Configuration;

namespace LongRunningJob.Core.Validation;

public class InputValidator(IOptions<ProcessingOptions> options) : IInputValidator
{
    private readonly int _maxLength = options.Value.MaxInputLength;

    public (bool IsValid, string? ErrorMessage) Validate(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return (false, "Input cannot be empty or whitespace.");

        if (input.Length > _maxLength)
            return (false, $"Input exceeds maximum length of {_maxLength} characters.");

        return (true, null);
    }
}
