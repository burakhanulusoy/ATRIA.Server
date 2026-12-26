using ATRIA.Application.Helpers;

namespace ATRIA.UnitTests.Helpers;

// Yüklenen dosya gerçekten söylediği türde mi? Adını değiştirip program yüklemeye karşı ilk savunma.
public class FileSignaturesTests
{
    private const string Word = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private static readonly byte[] PdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];        // %PDF-1.7
    private static readonly byte[] ZipBytes = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00];        // PK..
    private static readonly byte[] ProgramBytes = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];    // MZ: Windows programı (.exe)

    [Fact]
    public void RealFiles_AreAccepted()
    {
        Assert.True(FileSignatures.Matches(PdfBytes, "application/pdf"));
        Assert.True(FileSignatures.Matches(ZipBytes, Word));   // Office dosyaları aslında ZIP'tir
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/png")]
    [InlineData(Word)]
    public void ProgramDisguisedAsDocument_IsRejected(string claimedType)
    {
        Assert.False(FileSignatures.Matches(ProgramBytes, claimedType));
    }

    [Fact]
    public void UnknownType_IsRejected()
    {
        Assert.False(FileSignatures.Matches(PdfBytes, "text/html"));
    }

    [Fact]
    public void EmptyFile_IsRejected()
    {
        Assert.False(FileSignatures.Matches([], "application/pdf"));
    }
}