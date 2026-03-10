namespace LongRunningJob.Core.Validation;

public interface IInputValidator
{
    (bool IsValid, string? ErrorMessage) Validate(string? input);
}
