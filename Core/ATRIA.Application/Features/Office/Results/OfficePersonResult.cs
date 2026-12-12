using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Office.Results;

// Ofisteki bir kişi (masa kartı ve kişi menüsü)
public class OfficePersonResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;    // Menüde: "Mert Demir"
    public string FirstName { get; set; } = string.Empty;   // Masada: "Mert"
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public PresenceStatus Status { get; set; }
    public bool IsManager { get; set; }                      // Departman yöneticisi rozeti
}