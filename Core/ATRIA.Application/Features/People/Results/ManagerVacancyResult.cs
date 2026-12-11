namespace ATRIA.Application.Features.People.Results;

// Departman değiştirme ve hesap kapatmanın sonucu.
// Kişi bir departmanın yöneticisiyse o departman yöneticisiz kalır; Angular uyarı gösterir:
// "Yazılım departmanının yöneticisi kalmadı. Departmanlar sayfasından yeni yönetici seçin."
public record ManagerVacancyResult(bool DepartmentLeftWithoutManager, string? DepartmentName);