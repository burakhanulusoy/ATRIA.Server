using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.People.Helpers;

namespace ATRIA.UnitTests.People;

// Kullanıcı adı ve şirket kodu. Türkçe harfler en sık hatanın çıktığı yer: "I" küçülünce "ı", "İ" küçülünce "i" olmalı.
public class NameGeneratorTests
{
    [Theory]
    [InlineData("Çağrı", "Öztürk", "cagri.ozturk")]
    [InlineData("Ayşe Nur", "Kaya", "ayse.nur.kaya")]
    [InlineData("IŞIK", "İNCE", "isik.ince")]
    [InlineData("Ali-Rıza", "D'Angelo", "ali.riza.dangelo")]
    [InlineData("José", "Kaya", "jose.kaya")]
    public void LoginName_IsLowerCaseWithoutTurkishLetters(string firstName, string lastName, string expected)
    {
        Assert.Equal(expected, LoginNameGenerator.CreateBase(firstName, lastName));
    }

    [Theory]
    [InlineData(1, "ahmet.yilmaz")]
    [InlineData(2, "ahmet.yilmaz2")]
    public void SameName_GetsNumber(int number, string expected)
    {
        Assert.Equal(expected, LoginNameGenerator.WithNumber("ahmet.yilmaz", number));
    }

    [Theory]
    [InlineData("Nova Muhasebe", "NOV")]
    [InlineData("Çağrı Lojistik", "CAG")]
    [InlineData("İz Yapı", "IZY")]
    [InlineData("3M", "MXX")]   // Yeterli harf yoksa X ile tamamlanır
    public void CompanyCodePrefix_IsThreeLetters(string companyName, string expected)
    {
        Assert.Equal(expected, CompanyCodeGenerator.CreatePrefix(companyName));
    }
}