using VestAlign.Application.Features.Prospectuses;

namespace VestAlign.Application.UnitTests.Features.Prospectuses;

public sealed class PdfFileTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("%PDF-1.7", true)]
    [InlineData("%PDF", false)]
    [InlineData(" %PDF-1.7", false)]
    [InlineData("", false)]
    public void HasSignature_Content_DetectsPdf(string content, bool expected) =>
        Assert.Equal(expected, PdfFile.HasSignature(System.Text.Encoding.ASCII.GetBytes(content)));

    [Fact]
    public async Task ReadCapped_AtLimit_ReturnsAllBytes()
    {
        using var stream = new MemoryStream(new byte[100]);

        Assert.Equal(100, (await PdfFile.ReadCappedAsync(stream, 100, _ct))!.Length);
    }

    [Fact]
    public async Task ReadCapped_OverLimit_ReturnsNullWithoutReadingEverything()
    {
        using var stream = new MemoryStream(new byte[1_000_000]);

        Assert.Null(await PdfFile.ReadCappedAsync(stream, 100, _ct));
        Assert.True(stream.Position < 1_000_000);
    }
}
