namespace ATRIA.Domain.Enums;

// Talep geçmişindeki olaylar
public enum LeaveAction
{
    Submitted = 1,
    ManagerApproved = 2,
    ManagerRejected = 3,
    HumanResourcesApproved = 4,
    HumanResourcesRejected = 5,
    Cancelled = 6,
    Shortened = 7,          // İK başlamış bir izni kısalttı
    DocumentAdded = 8,      // Belge eklendi ya da değiştirildi
    DocumentRemoved = 9     // Talep sahibi belgeyi kaldırdı
}