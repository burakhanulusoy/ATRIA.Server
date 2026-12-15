namespace ATRIA.Domain.Enums;

// Raporlar için aktiflik durumu. Sadece DEĞİŞİM anları yazılır (her dakika değil).
public enum ActivityState
{
    Active = 1,    // Uygulama açık ve hareket var (bağlandı ya da uzaktan geri döndü)
    Away = 2,      // Uygulama açık ama şirketin "uzakta sayılma" süresi kadar hareket yok
    Offline = 3    // Uygulama kapandı (son sekme kapandı ya da sunucu durdu)
}