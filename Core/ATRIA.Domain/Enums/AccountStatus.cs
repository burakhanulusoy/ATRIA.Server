namespace ATRIA.Domain.Enums;

// Kullanıcı hesabının durumu. "Kişiler" ekranındaki Hesap sütunu ve filtresi.
public enum AccountStatus
{
    Draft = 1,              // Taslak: İK bilgileri kaydetti ama 6 zorunlu belge tamamlanmadı. Hesap yok, e-posta gitmedi, kimse görmez
    PendingFirstLogin = 2,  // İlk giriş bekleniyor: hesap açıldı, geçici şifre gitti. İlk girişte şifre değiştirmek ZORUNLU
    Active = 3,             // Aktif: şifresini değiştirmiş, uygulamayı kullanıyor
    Closed = 4              // Kapalı: "Hesabı kapat" ile kapatıldı. Giriş yapamaz, sohbetlerde "Ayrıldı" etiketiyle görünür
}