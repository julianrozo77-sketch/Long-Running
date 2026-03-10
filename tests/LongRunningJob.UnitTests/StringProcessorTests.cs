using System.Text;
using LongRunningJob.Core.Services;

namespace LongRunningJob.UnitTests;

public class StringProcessorTests
{
    private readonly StringProcessor _processor = new();

    [Fact]
    public void Process_HelloWorld_MatchesPdfExample()
    {
        var result = _processor.Process("Hello, World!");

        // From PDF: ' 1!1,1H1W1d1e1l3o2r1/SGVsbG8sIFdvcmxkIQ=='
        Assert.Equal(" 1!1,1H1W1d1e1l3o2r1/SGVsbG8sIFdvcmxkIQ==", result.OutputString);
        Assert.Equal(result.OutputString.Length, result.TotalLength);
    }

    [Fact]
    public void Process_EmptyString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _processor.Process(""));
    }

    [Fact]
    public void Process_NullString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentNullException>(() => _processor.Process(null!));
    }

    [Fact]
    public void Process_SingleChar_ReturnsCorrectFormat()
    {
        var result = _processor.Process("a");

        var expectedBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("a"));
        Assert.Equal($"a1/{expectedBase64}", result.OutputString);
    }

    [Fact]
    public void Process_RepeatedChars_CountsCorrectly()
    {
        var result = _processor.Process("aaa");

        var expectedBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("aaa"));
        Assert.Equal($"a3/{expectedBase64}", result.OutputString);
    }

    [Fact]
    public void Process_MixedCaseAndSymbols_SortsOrdinal()
    {
        // DELTA-12: Ordinal order: ' ' (32) < '!' (33) < 'A' (65) < 'a' (97) < 'z' (122)
        var input = "zA! a";
        var result = _processor.Process(input);
        var charPart = result.OutputString.Split('/')[0];

        // Expected ordinal sort: space, !, A, a, z — each with count 1
        Assert.StartsWith(" 1!1A1a1z1", charPart);
    }

    [Fact]
    public void Process_InputWithSlash_ProducesValidOutput()
    {
        // DELTA-12: "/" in input becomes a counted character
        var input = "a/b";
        var result = _processor.Process(input);

        // Verify Base64 portion decodes correctly
        // Use LastIndexOf because "/" appears in char counts too
        var lastSlashIndex = result.OutputString.LastIndexOf('/');
        var base64Part = result.OutputString[(lastSlashIndex + 1)..];
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64Part));
        Assert.Equal(input, decoded);
    }

    [Fact]
    public void Process_AccentedChars_SortsCorrectly()
    {
        var input = "café";
        var result = _processor.Process(input);

        Assert.Contains("/", result.OutputString);
        var lastSlashIndex = result.OutputString.LastIndexOf('/');
        var base64Part = result.OutputString[(lastSlashIndex + 1)..];
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64Part));
        Assert.Equal(input, decoded);
    }

    [Fact]
    public void Process_MultiCodepointEmoji_ProcessesAtUtf16Level()
    {
        // DELTA-6: 👨‍👩‍👧‍👦 = 7 UTF-16 code units
        var input = "👨‍👩‍👧‍👦";
        var result = _processor.Process(input);

        Assert.NotNull(result.OutputString);
        Assert.Contains("/", result.OutputString);

        // Verify Base64 roundtrips
        var lastSlashIndex = result.OutputString.LastIndexOf('/');
        var base64Part = result.OutputString[(lastSlashIndex + 1)..];
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64Part));
        Assert.Equal(input, decoded);
    }

    [Fact]
    public void Process_WhitespaceVariants_ProcessesCorrectly()
    {
        var input = " \t\n";
        var result = _processor.Process(input);

        Assert.Contains("/", result.OutputString);
        Assert.True(result.TotalLength > 0);
    }

    [Fact]
    public void Process_LongString_PerformsAdequately()
    {
        var input = new string('x', 10_000);
        var result = _processor.Process(input);

        Assert.Contains("x10000/", result.OutputString);
    }

    [Fact]
    public void Process_AllUniqueChars_EachCountIsOne()
    {
        var result = _processor.Process("abc");
        var charPart = result.OutputString.Split('/')[0];

        Assert.Equal("a1b1c1", charPart);
    }

    [Fact]
    public void Process_NumericInput_ProducesValidOutput()
    {
        var result = _processor.Process("12345");

        Assert.Contains("/", result.OutputString);

        var slashIndex = result.OutputString.LastIndexOf('/');
        var base64Part = result.OutputString[(slashIndex + 1)..];
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64Part));
        Assert.Equal("12345", decoded);
        Assert.Equal(result.OutputString.Length, result.TotalLength);
    }

    [Fact]
    public void Process_Base64Portion_DecodesBackToInput()
    {
        var input = "Testing 123!";
        var result = _processor.Process(input);

        var lastSlashIndex = result.OutputString.LastIndexOf('/');
        var base64 = result.OutputString[(lastSlashIndex + 1)..];
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64));

        Assert.Equal(input, decoded);
    }
}
