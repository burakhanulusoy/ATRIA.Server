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

    // Şirket raporu: "Sirket_Raporu_2026-12-01_2026-12-31.pdf"; departman seçiliyse "Sirket_Raporu_Idari_Ofis_2026-12-01_2026-12-31.xlsx"
    public static string ForCompanyReport(string? departmentName, DateOnly from, DateOnly to, string extension)
    {
        string scope = departmentName is null ? string.Empty : $"{PersonPart(departmentName, string.Empty)}_";
        return $"Sirket_Raporu_{scope}{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.{extension}";
    }

    // İzin defteri: "Izin_Defteri_2026.pdf", "Izin_Defteri_2026_Yazilim.xlsx", "Izin_Defteri_2026_Ahmet_Yilmaz.pdf"
    public static string ForLeaveLedger(int year, string? part, string extension)
    {
        return part is null ? $"Izin_Defteri_{year}.{extension}" : $"Izin_Defteri_{year}_{part}.{extension}";
    }
}