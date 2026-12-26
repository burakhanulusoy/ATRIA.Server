using ATRIA.Application.Helpers;

namespace ATRIA.UnitTests.Helpers;

// Telefon, e-posta ve kimlik numarası ekranda hiçbir zaman tam görünmemeli
public class ContactMaskTests
{
    [Fact]
    public void Phone_ShowsOnlyOperatorAndLastTwoDigits()
    {
        Assert.Equal("0500 *** ** 33", ContactMask.Phone("+905001112233"));
    }

    [Theory]
    [InlineData("ahmet.yilmaz@abcyazilim.com", "ah***@abcyazilim.com")]
    [InlineData("al@abcyazilim.com", "a***@abcyazilim.com")]   // Kısa adda tek harf, yoksa adın tamamı görünürdü
    public void Email_ShowsOnlyFirstLetters(string email, string expected)
    {
        Assert.Equal(expected, ContactMask.Email(email));
    }

    [Fact]
    public void NationalId_ShowsOnlyLastFourDigits()
    {
        Assert.Equal("*******0146", ContactMask.NationalId("10000000146"));
    }
}