using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Domain.Entities;

// Sistemdeki her kullanıcı (uygulama sahibi dahil).
// IdentityUser<Guid>'den gelenler: UserName, Email, PhoneNumber, PasswordHash, kilitleme (lockout) alanları...
// Kişisel ve özlük bilgileri (T.C. no, doğum tarihi, adres, acil durum kişisi, sözleşme, izin hakkı) burada DEĞİL:
// onlar kişi ekleme modülünde ayrı bir "EmployeeProfile" tablosunda olacak. AppUser sadece giriş ve kimlik için.
public class AppUser : IdentityUser<Guid>, IAuditableEntity
{
    public AppUser() => Id = Guid.CreateVersion7();

    // ---------- KİMLİK ----------

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    // Hesaplanan alan: veritabanında sütun OLMAZ (Persistence'ta Ignore edilecek), sadece kodda kolaylık.
    public string FullName => $"{FirstName} {LastName}";

    // Azure'daki fotoğraf dosyasının YOLU, adresi değil. Örnek: "{şirketId}/{kullanıcıId}/{dosyaId}.jpg"
    // Konteyner gizli; gösterilecek adres her istekte 2 saatlik imzalı bağlantı olarak üretilir.
    // Adres saklasaydık 2 saat sonra geçersiz olurdu.
    public string? ProfilePhotoPath { get; set; }

    // Ünvan: "Backend Geliştirici". Rol yetkiyi belirler, ekranda ise ünvan görünür; kimsenin kartında "Çalışan" yazmaz.
    public string Title { get; set; } = string.Empty;

    // ---------- GİRİŞ ----------

    // Kullanıcının gördüğü ve girdiği kullanıcı adı: "oguz.nalbant".
    // Boş olabilir: taslakta henüz yok, "Kişiyi ekle ve e-posta gönder" anında üretilir.
    // Identity'nin UserName'i ise boş olamadığı için taslakta ona geçici olarak "draft:{Id}" yazılır
    // (şifresi olmadığı için bu değerle kimse giriş yapamaz).
    // Etkinleşince UserName = "ŞİRKETKODU:kullanıcıadı" olur. Ayrıntısı etkinleştirme adımında.
    public string? LoginName { get; set; }

    public AccountStatus Status { get; set; } = AccountStatus.Draft;

    // "Kişiler" ekranındaki Son giriş sütunu. Hiç girmediyse boş ("Henüz giriş yapmadı").
    public DateTime? LastLoginAt { get; set; }

    // İlk girişte KVKK aydınlatma metnine "Okudum, onaylıyorum" dediği an (UTC). Kanıt olarak saklanır.
    public DateTime? KvkkAcceptedAt { get; set; }


    // Onayladığı en son KVKK metninin sürümü ve onay anı (UTC). Güncel sürümden eskiyse girişte metni tekrar görür
    // (KvkkNotice). KvkkAcceptedAt ilk onay olarak kalır; bu ikisi en son onayı tutar.
    public int? KvkkAcceptedVersion { get; set; }
    public DateTime? KvkkVersionAcceptedAt { get; set; }

    // E-posta ve cep telefonunun en son değiştiği an (UTC). Biri değişince kişi diğerini 24 saat değiştiremez
    // (Profilim'deki kendi değişikliğinde; İK'nın değişikliğini bu kural engellemez).
    public DateTime? EmailChangedAt { get; set; }
    public DateTime? PhoneChangedAt { get; set; }

    // İK'nın müdür için yazdığı, 24 saat sonra geçerli olacak numara. Bu sürede kodlar ESKİ numaraya (PhoneNumber) gider;
    // müdür istemediği değişikliği durdurabilsin. Bekleyen değişiklik yoksa ikisi de boş.
    public string? PendingPhoneNumber { get; set; }
    public DateTime? PendingPhoneEffectiveAt { get; set; }

    public void ClearPendingPhone()
    {
        PendingPhoneNumber = null;
        PendingPhoneEffectiveAt = null;
    }


    // Şifrenin en son değiştiği an (UTC): Şifremi unuttum (P4) ve Şifreyi değiştir (P5). Profilim'deki "Son değişiklik".
    public DateTime? PasswordChangedAt { get; set; }


    // Kişi bir güvenlik e-postasındaki "Bu işlemi ben yapmadım" ile hesabını güvenliğe aldığı an (UTC; Profilim P8).
    // Doluyken giriş, Şifremi unuttum ve token yenileme kapalı. Durum (Status) değişmez: kişi sohbette, raporda, ofiste görünür.
    // İK "Geçici şifre gönder" ile açar (alan boşalır, durum İlk giriş bekleniyor olur).
    public DateTime? SecuredAt { get; set; }


    // Profilim > Bildirimler (P9). Sunucuda saklanır ki her cihazda aynı olsun; uygulayan Angular'dır
    // (masaüstü bildirimi için tarayıcı ayrıca her cihazda izin ister). Hepsi varsayılan açık.
    public bool MessageSoundEnabled { get; set; } = true;          // Özel mesaj ve bahsedilmede kısa ses
    public bool MeetingAlertsEnabled { get; set; } = true;         // Toplantı daveti ve görev onayı isteğinde ses ve bildirim
    public bool MuteDuringMeetings { get; set; } = true;           // Toplantıdayken mesaj ve bildirim sesleri kapalı
    public bool DesktopNotificationsEnabled { get; set; } = true;  // Sekme arka plandayken de bildirim
    public bool NotificationSoundEnabled { get; set; } = true;     // Zile önemli bildirim gelince kısa ses

    // Bildirim panelini en son açtığı an (UTC): zildeki sayı bundan sonra gelenleri sayar
    public DateTime? NotificationsSeenAt { get; set; }


    public bool AssistantMuted { get; set; }   // Atria Asistan sohbeti sessizde: mesaj gelir, ses ve bildirim olmaz

    // Kişinin KENDİ seçtiği durum (Müsait / Meşgul / Sahada). Veritabanında durur: sunucu yeniden başlasa da kaybolmaz.
    // Ekranda görünen durum bundan ve canlı bilgilerden hesaplanır (bağlı değilse Çevrimdışı, toplantıdaysa Toplantıda...).
    public PresenceStatus ChosenStatus { get; set; } = PresenceStatus.Available;

    // ---------- ŞİRKET VE DEPARTMAN ----------

    // Uygulama sahibinde BOŞ, çünkü o hiçbir şirkete ait değil. Diğer herkeste dolu.
    // (Bu yüzden AppUser, CompanyId'si zorunlu olan CompanyEntity'den de türemiyor.)
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    // Kişinin departmanı (ofis haritasındaki katı). Uygulama sahibinde ve taslakta boş olabilir.
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Ofisteki masası. İkisi de boşsa masası yok: ofiste katın "Diğer" bölümünde görünür.
    public Guid? DeskGroupId { get; set; }
    public DeskGroup? DeskGroup { get; set; }
    public int? DeskIndex { get; set; }          // Grubun kaçıncı masası (0'dan başlar)

    // ---------- ÖZLÜK ----------

    // Kişisel ve iş bilgileri (bire bir). Uygulama sahibinde ve test kullanıcılarında boş olabilir.
    public EmployeeProfile? Profile { get; set; }

    // Özlük dosyasındaki belgeler (güncel + geçmiş).
    public ICollection<EmployeeDocument> Documents { get; set; } = new List<EmployeeDocument>();

    // ---------- ZAMAN (IAuditableEntity) ----------

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

}