using ATRIA.Application.Features.People.Helpers;

namespace ATRIA.Application.Features.Reports.Helpers;

// Rapor dosya adları Türkçe karakter içermez (her sistemde sorunsuz)
public static class ReportFileName
{
    // "Ahmet Yılmaz" -> "Ahmet_Yilmaz" (kullanıcı adı kuralıyla sadeleştirip her parçanın baş harfi büyük)
    public static string PersonPart(string firstName, string lastName)
    {
        IEnumerable<string> parts = LoginNameGenerator.CreateBase(firstName, lastName)
            .Split('.', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]);

        return string.Join('_', parts);
    }
}