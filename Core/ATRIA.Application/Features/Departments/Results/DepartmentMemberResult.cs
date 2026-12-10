namespace ATRIA.Application.Features.Departments.Results;

// Departmandaki bir kişinin ekranda görünen bilgileri (detaydaki kişi satırı ve yönetici kartı).
// AppUser'ın sadece bu 4 alanı Angular'a gider; e-posta, şifre hash'i gibi alanlar gitmez.
public class DepartmentMemberResult
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;   // "Derya Uçar"
    public string Title { get; set; } = string.Empty;      // "Finans Yöneticisi"
    public string? ProfilePhotoUrl { get; set; }           // Yoksa Angular baş harfleri (DU) gösterir
}