namespace ATRIA.Domain.Enums;

// Görevin durumu. "Gecikti" burada YOK: veritabanında tutulmaz, sorgu anında hesaplanır
// (durum Yapılacak ve bitiş tarihi geçmiş). Böylece her gece durum güncelleyen bir işe gerek kalmaz.
public enum WorkTaskStatus
{
    ToDo = 1,               // Yapılacak
    AwaitingApproval = 2,   // Onay bekliyor: kişi "Yaptım" dedi, yönetici onayı bekleniyor (sadece toplantı görevleri)
    Done = 3                // Yapıldı
}





