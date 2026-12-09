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

    // Profil fotoğrafı (Azure Blob). Yoksa ekranda baş harfler (AY) gösterilir.
    public string? ProfilePhotoUrl { get; set; }

    // Ünvan: "Backend Geliştirici". Rol yetkiyi belirler, ekranda ise ünvan görünür; kimsenin kartında "Çalışan" yazmaz.
    public string Title { get; set; } = string.Empty;

    // ---------- GİRİŞ ----------

    // Kullanıcının gördüğü ve girdiği kullanıcı adı: "oguz.nalbant".
    // Identity'nin kendi UserName alanı BÜTÜN sistemde benzersiz olmak zorunda. Farklı şirketlerde aynı kullanıcı adı
    // olabilsin diye UserName'e "ŞİRKETKODU:kullanıcıadı" yazacağız (örn. "NOV-8862:oguz.nalbant").
    // Kullanıcı bunu hiç görmez; giriş ekranındaki 3 alanı (kod + ad + şifre) birleştirip biz buluruz. Ayrıntısı giriş adımında.
    public string LoginName { get; set; } = string.Empty;

    public AccountStatus Status { get; set; } = AccountStatus.Draft;

    // "Kişiler" ekranındaki Son giriş sütunu. Hiç girmediyse boş ("Henüz giriş yapmadı").
    public DateTime? LastLoginAt { get; set; }

    // İlk girişte KVKK aydınlatma metnine "Okudum, onaylıyorum" dediği an (UTC). Kanıt olarak saklanır.
    public DateTime? KvkkAcceptedAt { get; set; }

    // ---------- ŞİRKET VE DEPARTMAN ----------

    // Uygulama sahibinde BOŞ, çünkü o hiçbir şirkete ait değil. Diğer herkeste dolu.
    // (Bu yüzden AppUser, CompanyId'si zorunlu olan CompanyEntity'den de türemiyor.)
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    // Kişinin departmanı (ofis haritasındaki katı). Uygulama sahibinde ve taslakta boş olabilir.
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // ---------- ZAMAN (IAuditableEntity) ----------

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}