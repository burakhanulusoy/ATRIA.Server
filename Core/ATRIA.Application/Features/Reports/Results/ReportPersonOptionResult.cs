namespace ATRIA.Application.Features.Reports.Results;

// Kişi arama sonucu (yöneticinin kişi raporu için)
public class ReportPersonOptionResult
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public bool IsClosed { get; set; }      // Kapatılmış hesap (sadece müdürde gelir); ekranda "Ayrıldı"
}