namespace ATRIA.Domain.Enums;

// Özlük dosyasındaki belge türleri ("Yeni kişi, belgeler" ekranı).
// Tasarımdaki "Vesikalık fotoğraf: Profil fotoğrafından" ayrı bir belge değil, profil fotoğrafı kullanılıyor; burada yok.
public enum DocumentType
{
    // ---------- ZORUNLU (6'sı yüklenmeden hesap açılmaz) ----------
    IdentityCard = 1,         // Kimlik fotokopisi (ön ve arka yüz, tek dosya)
    EmploymentContract = 2,   // İmzalı iş sözleşmesi
    Diploma = 3,              // Diploma (en son mezun olunan okul)
    Residence = 4,            // İkametgah (e-Devlet'ten)
    HealthReport = 5,         // İşe giriş sağlık raporu — ÖZEL NİTELİKLİ veri, geçerlilik bitişi var
    CriminalRecord = 6,       // Adli sicil kaydı — ÖZEL NİTELİKLİ veri

    // ---------- İSTEĞE BAĞLI ----------
    Cv = 7,                   // CV
    MilitaryStatus = 8,       // Askerlik durum belgesi
    Certificate = 9,          // Sertifikalar (birden fazla olabilir)
    SgkEntryNotice = 10       // SGK işe giriş bildirgesi
}