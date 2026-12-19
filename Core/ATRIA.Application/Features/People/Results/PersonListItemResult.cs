using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Results;

// Kişiler tablosundaki bir satır
public class PersonListItemResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }          // Yoksa Angular baş harfleri gösterir ("AY")
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? Role { get; set; }
    public AccountStatus Status { get; set; }
    public DateTime? LastLoginAt { get; set; }            // null: "Henüz giriş yapmadı"
    public DateTime? SecuredAt { get; set; }              // Doluysa Hesap sütununda "Güvenliğe alındı" (Profilim P8)

    // Özlük dosyası sütunu: "6 / 6" ya da "Sağlık raporu 12 günde bitiyor"
    public int RequiredDocumentCount { get; set; }
    public int UploadedRequiredDocumentCount { get; set; }
    public DateOnly? HealthReportExpiresOn { get; set; }
    public int? HealthReportDaysLeft { get; set; }        // Eksi ise süresi dolmuş. Angular 30 günün altında uyarı gösterir.
}