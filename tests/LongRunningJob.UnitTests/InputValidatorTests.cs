using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Validation;
using Microsoft.Extensions.Options;

namespace LongRunningJob.UnitTests;

public class InputValidatorTests
{
    private readonly InputValidator _validator;

    public InputValidatorTests()
    {
        var options = Options.Create(new ProcessingOptions { MaxInputLength = 100 });
        _validator = new InputValidator(options);
    }

    [Fact]
    public void Validate_Null_ReturnsInvalid()
    {
        var (isValid, errorMessage) = _validator.Validate(null);

        Assert.False(isValid);
        Assert.NotNull(errorMessage);
    }

    [Fact]
    public void Validate_Empty_ReturnsInvalid()
    {
        var (isValid, errorMessage) = _validator.Validate("");

        Assert.False(isValid);
        Assert.NotNull(errorMessage);
    }

    [Fact]
    public void Validate_WhitespaceOnly_ReturnsInvalid()
    {
        // DELTA-12
        var (isValid, errorMessage) = _validator.Validate("   \t\n  ");

        Assert.False(isValid);
        Assert.NotNull(errorMessage);
    }

    [Fact]
    public void Validate_ExceedsMaxLength_ReturnsInvalid()
    {
        var longInput = new string('a', 101);
        var (isValid, errorMessage) = _validator.Validate(longInput);

        Assert.False(isValid);
        Assert.Contains("100", errorMessage!);
    }

    [Fact]
    public void Validate_ExactlyMaxLength_ReturnsValid()
    {
        var input = new string('a', 100);
        var (isValid, _) = _validator.Validate(input);

        Assert.True(isValid);
    }

    [Fact]
    public void Validate_ValidInput_ReturnsValid()
    {
        var (isValid, errorMessage) = _validator.Validate("Hello, World!");

        Assert.True(isValid);
        Assert.Null(errorMessage);
    }

    [Fact]
    public void Validate_SingleChar_ReturnsValid()
    {
        var (isValid, _) = _validator.Validate("a");

        Assert.True(isValid);
    }
}
