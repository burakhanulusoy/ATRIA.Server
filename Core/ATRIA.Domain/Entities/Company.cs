using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

/// <summary>
/// Atria'yı kullanan şirket. Uygulama sahibi kurar.
/// Şirketin kendisi bir şirkete ait olmadığı için CompanyEntity'den değil BaseEntity'den türer.
/// </summary>
public class Company : BaseEntity
{
    // ---------- ŞİRKET KİMLİĞİ (sadece uygulama sahibi değiştirir, müdürde salt okunur) ----------

    /// <summary>Şirket adı. Örnek: "ABC Yazılım A.Ş."</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Şirket kodu. Örnek: "ABC-4821". Sistem üretir, benzersizdir.
    /// Giriş ekranında kullanıcı adı ve şifreyle birlikte girilir; böylece farklı şirketlerde aynı kullanıcı adı karışmaz.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Sektör. Örnek: "Yazılım ve bilişim". Tasarımda liste dışı sektörler de var (Mimarlık, Tasarım),
    /// bu yüzden enum değil metin.
    /// </summary>
    public string Sector { get; set; } = string.Empty;

    /// <summary>Vergi dairesi. Örnek: "Kadıköy".</summary>
    public string TaxOffice { get; set; } = string.Empty;

    /// <summary>Vergi numarası (10 hane).</summary>
    public string TaxNumber { get; set; } = string.Empty;

    // ---------- LOGO VE İLETİŞİM (müdür değiştirebilir) ----------

    /// <summary>Logo adresi (Azure Blob). Giriş ekranında ve PDF tutanaklarda görünür. İsteğe bağlı.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Şirket telefonu.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Şirket e-postası.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Açık adres.</summary>
    public string Address { get; set; } = string.Empty;

    // ---------- MESAİ (raporlar sadece bu aralığı sayar; geç kalma takibi YOK) ----------

    /// <summary>Mesai başlangıcı. Varsayılan 09:00.</summary>
    public TimeOnly WorkStartTime { get; set; } = new(9, 0);

    /// <summary>Mesai bitişi. Varsayılan 18:00.</summary>
    public TimeOnly WorkEndTime { get; set; } = new(18, 0);

    /// <summary>Çalışma günleri. Varsayılan hafta içi.</summary>
    public WorkDays WorkDays { get; set; } = WorkDays.Weekdays;


    // Öğle arası (16 Aralık 2026 kararı). Raporlarda planlanan mesaiden ve bütün sürelerden düşülür
    // (İş Kanunu 68: ara dinlenmesi çalışma süresinden sayılmaz). İkisi de boşsa öğle arası yok.
    // Mesai saatlerinin içinde olmalı (UpdateCompanySettingsValidator). Varsayılan 12:00-13:00.
    public TimeOnly? LunchStartTime { get; set; } = new(12, 0);
    public TimeOnly? LunchEndTime { get; set; } = new(13, 0);

    // ---------- İZİN AYARLARI (müdür ve İK değiştirebilir) ----------

    /// <summary>Yeni eklenen kişilere verilen yıllık izin hakkı (iş günü). Kişiye özel hakkı İK profilden değiştirir.</summary>
    public int DefaultAnnualLeaveDays { get; set; } = 30;

    /// <summary>Türkiye resmi tatilleri otomatik eklensin mi? Eklenirse izin günü sayılmaz, takvimlerde görünür.</summary>
    public bool AutoAddPublicHolidays { get; set; } = true;

    /// <summary>Bir kişinin aynı anda en fazla kaç bekleyen izin talebi olabilir.</summary>
    public int MaxPendingLeaveRequests { get; set; } = 3;
    // Mazeret izni yıllık üst sınırı (gün). İK değiştirebilir.
    public int ExcuseLeaveDaysPerYear { get; set; } = 5;


    // ---------- RAPOR AYARLARI (müdür ve İK; sınırlar UpdateReportSettingsValidator'da) ----------

    // Bu kadar dakika hareket olmazsa "Uzakta" (ofis ekranı ve raporlar). Varsayılan 15, 10-60.
    public int AwayAfterMinutes { get; set; } = ReportLimits.DefaultAwayAfterMinutes;

    // Ham aktiflik kayıtları kaç gün tutulur (sonra gece işi siler, KVKK). Varsayılan 90, 30-365.
    public int ActivityRetentionDays { get; set; } = 90;

    // Günlük rapor özetleri kaç ay tutulur. Varsayılan 24, 12-60.
    public int DailySummaryRetentionMonths { get; set; } = 24;


    // (YENİ) İşlem kayıtları kaç ay tutulur (sonra gece işi gerçekten siler, KVKK). Varsayılan 24, 12-60.
    public int AuditLogRetentionMonths { get; set; } = ReportLimits.DefaultAuditLogRetentionMonths;


    // Gece işinin özetlediği son gün (Türkiye takvimi). Boşsa hiç özetlenmedi. Sunucu kapalı kaldıysa gece işi
    // bu günden sonrasını (en fazla 31 gün geriye) tamamlar. Kullanıcı ayarı değil, sadece gece işi yazar.
    public DateOnly? ActivitySummarizedThrough { get; set; }





    // ---------- TOPLANTI ----------

    // Toplantı odalarının kişi sınırı. Varsayılan 10, en fazla 20 (sınırı Application'daki validator kontrol eder).
    // Toplantılar LiveKit (SFU) üzerinden çalıştığı için 20 kişide de akıcıdır;
    // birebir aramalar ise doğrudan WebRTC ile yapılır, bu sınırdan etkilenmez.
    public int MeetingCapacity { get; set; } = 10;

    // ---------- ABONELİK (sadece uygulama sahibi değiştirir; ödeme şimdilik yok) ----------

    /// <summary>Paket.</summary>
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Trial;

    /// <summary>Şirketin durumu. Yeni şirket "Kurulumda" başlar, müdür ilk girişini tamamlayınca (şifresini belirleyince) "Aktif" olur.</summary>
    public CompanyStatus Status { get; set; } = CompanyStatus.Setup;

    /// <summary>Abonelik bitiş tarihi (sadece gün, saat yok).</summary>
    public DateOnly SubscriptionEndDate { get; set; }

    /// <summary>Kişi sınırı. Şirketteki aktif kullanıcı sayısı bunu geçemez.</summary>
    public int UserLimit { get; set; }


    // ---------- ASKIYA ALMA VE ABONELİK UYARILARI (O2) ----------

    // Askıdayken dolu, askıdan çıkınca boşalır (geçmişi işlem kaydında). Not sadece uygulama sahibinin ekranında görünür.
    public CompanySuspensionReason? SuspensionReason { get; set; }
    public string? SuspensionNote { get; set; }
    public DateTime? SuspendedAt { get; set; }

    // Gece işinin gönderdiği son "aboneliğiniz bitiyor" e-postası: hangi bitiş tarihi için ve hangisi (7 ya da 1 gün kala).
    // Bitiş tarihi değişince eski kayıt kendiliğinden geçersiz olur; yeni tarih için uyarılar baştan gider.
    public DateOnly? ExpiryWarningEndDate { get; set; }
    public int? ExpiryWarningDaysLeft { get; set; }

    // ---------- İLİŞKİLER ----------

    /// <summary>Şirketin departmanları (ofis haritasındaki katlar).</summary>
    public ICollection<Department> Departments { get; set; } = new List<Department>();
    // Şirketin kullanıcıları (YENİ). Kişi sınırı (UserLimit) kontrolü bu listeye bakar.
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
}