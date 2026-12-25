namespace ATRIA.Application.Features.People.Results;

// Hesap kapatmanın sonucu. Angular iki uyarı gösterebilir:
// "Yazılım departmanının yöneticisi kalmadı. Departmanlar sayfasından yeni yönetici seçin."
// "Kişinin 2 izni iptal edildi." (bekleyen talepler ve başlamamış izinler)
public record CloseAccountResult(bool DepartmentLeftWithoutManager, string? DepartmentName, int CancelledLeaveCount);