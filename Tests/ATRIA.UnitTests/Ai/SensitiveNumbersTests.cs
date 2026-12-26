using ATRIA.Application.Features.Ai.Helpers;

namespace ATRIA.UnitTests.Ai;

// T.C. kimlik, kart ve IBAN numarası yapay zekâya gitmemeli (KVKK). Buradaki numaralar herkesin kullandığı deneme numaralarıdır.
public class SensitiveNumbersTests
{
    [Theory]
    [InlineData("10000000146")]                        // T.C. kimlik
    [InlineData("4242 4242 4242 4242")]                // Kart
    [InlineData("TR33 0006 1005 1978 6457 8413 26")]   // IBAN
    public void SensitiveNumber_IsHidden(string number)
    {
        string hidden = new SensitiveNumbers().Hide($"Numaram {number} olarak kayıtlı.");

        Assert.Equal("Numaram [gizli numara 1] olarak kayıtlı.", hidden);
    }

    [Theory]
    [InlineData("12345678901")]     // 11 hane ama kontrol hanesi tutmuyor
    [InlineData("Sipariş 45871")]
    public void OrdinaryNumber_IsNotHidden(string text)
    {
        Assert.Equal(text, new SensitiveNumbers().Hide(text));
    }

    [Fact]
    public void HiddenNumber_IsPutBackIntoTheAnswer()
    {
        var numbers = new SensitiveNumbers();
        numbers.Hide("Kimlik numaram 10000000146");

        (string text, IReadOnlyList<SensitiveNumberKind> restored) = numbers.Restore("Dilekçe: [gizli numara 1]");

        Assert.Equal("Dilekçe: 10000000146", text);
        Assert.Equal(SensitiveNumberKind.Identity, Assert.Single(restored));
    }

    [Fact]
    public void SameNumber_GetsTheSameMark()
    {
        var numbers = new SensitiveNumbers();

        Assert.Equal(numbers.Hide("10000000146"), numbers.Hide("10000000146"));
    }
}