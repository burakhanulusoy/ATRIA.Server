namespace ATRIA.Application.Contracts.Infrastructure;

// E-posta gönderme. Her e-posta türü için AYRI bir metot var:
// handler'lar HTML yazmaz, sadece "şu kişiye hesap açıldı e-postası gönder" der ve verileri verir.
// Şablonun nasıl göründüğü Infrastructure'ın işi. İleride yeni e-postalar eklenecek
// (doğrulama kodu, şifremi unuttum, belge hatırlatması...).
public interface IEmailService
{
    Task SendAccountCreatedAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default);
    // "Geçici şifreniz yenilendi": İK geçici şifreyi yeniden gönderdiğinde
    Task SendTemporaryPasswordResetAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default);

    // ---------- İZİN E-POSTALARI (kuyruktan, Hangfire işçisi çağırır) ----------
    // Onaylayıcıya: "Onayınızı bekleyen bir izin talebi var" (yeni talep ya da yönetici onayından gelen talep)
    Task SendLeaveApprovalRequestedAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "İzin talebiniz yönetici onayından geçti, İK onayında"
    Task SendLeaveForwardedToHumanResourcesAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "İzniniz onaylanmıştır" ve tarihler
    Task SendLeaveApprovedAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Departman yöneticisine: "Ekibinizden X'in izni kesinleşti"
    Task SendTeamLeaveApprovedAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "İzin talebiniz reddedildi", reddedenin adı, rolü ve gerekçe
    Task SendLeaveRejectedAsync(LeaveEmail email, CancellationToken cancellationToken = default);

    // Onaylayanlara: "Çalışan onaylı iznini iptal etti"
    Task SendLeaveCancelledToApproversAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "İzniniz İK tarafından iptal edildi"
    Task SendLeaveCancelledByHumanResourcesAsync(LeaveEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "İzniniz kısaltıldı" ve yeni tarihler
    Task SendLeaveShortenedAsync(LeaveEmail email, CancellationToken cancellationToken = default);

    // Çalışana: "İzin bakiyeniz güncellendi" (İK düzeltmesi)
    Task SendLeaveBalanceAdjustedAsync(LeaveBalanceEmail email, CancellationToken cancellationToken = default);
    // Çalışana: "Yıllık izin hakkınız güncellendi"
    Task SendLeaveEntitlementChangedAsync(LeaveBalanceEmail email, CancellationToken cancellationToken = default);

    // ---------- GÜVENLİK E-POSTALARI ----------
    // Hesap sahibine: "Hesabınız geçici olarak kilitlendi" (art arda hatalı şifre); zaman, IP ve cihazla
    Task SendAccountLockedAsync(AccountLockedEmail email, CancellationToken cancellationToken = default);

    // Hesap sahibine: "Şifreniz doğru girildi ama kod doğrulanamadı" (girişte kod 5 kez yanlış girildi)
    Task SendLoginCodeFailedAsync(LoginCodeFailedEmail email, CancellationToken cancellationToken = default);

    // Uygulama sahibine: "Yedek kodla giriş yapıldı" (kalan kod sayısıyla)
    Task SendBackupCodeUsedAsync(BackupCodeUsedEmail email, CancellationToken cancellationToken = default);

    // İK'lara ve müdüre (müdürün hesabıysa İK'lara ve uygulama sahibine): "<kişi> hesabını güvenliğe aldı" (Profilim P8)
    Task SendAccountSecuredAsync(AccountSecuredEmail email, CancellationToken cancellationToken = default);

    // Hesap sahibine: "Telefon numaranız değiştirildi" (İK ya da müdür değiştirdi); yeni numara maskeli
    Task SendPhoneNumberChangedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default);

    // Müdüre: "Telefon numaranız değiştirilecek" (İK değiştirdi, 24 saat sonra geçerli); yeni numara maskeli
    Task SendPhoneNumberChangeScheduledAsync(ContactChangedEmail email, CancellationToken cancellationToken = default);


    // ESKİ adrese: "E-posta adresiniz değiştirildi"; yeni adres maskeli
    Task SendEmailAddressChangedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default);

    // YENİ adrese: "Bu adres Atria hesabınıza tanımlandı"
    Task SendEmailAddressAddedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default);


    // Hesap sahibine: "Şifreniz sıfırlandı" (Şifremi unuttum); zaman, IP ve cihazla
    Task SendPasswordResetAsync(PasswordChangedEmail email, CancellationToken cancellationToken = default);

    // Hesap sahibine: "Şifreniz değiştirildi" (Profilim > Şifreyi değiştir); zaman, IP ve cihazla
    Task SendPasswordChangedAsync(PasswordChangedEmail email, CancellationToken cancellationToken = default);


    // Doğrulama kodu (P6 yeni adres, P7 telefon değişikliği). Kuyruğa GİRMEZ, beklenerek gönderilir: kod Hangfire'da saklanmasın.
    Task SendVerificationCodeAsync(VerificationCodeEmail email, CancellationToken cancellationToken = default);

    // ESKİ adrese: "E-posta adresiniz değiştirildi" (kişi Profilim'den kendisi değiştirdi); yeni adres maskeli
    Task SendSelfEmailChangedAsync(SelfContactChangedEmail email, CancellationToken cancellationToken = default);


    // Kayıtlı adrese: "Telefon numaranız değiştirildi" (kişi Profilim'den kendisi değiştirdi); yeni numara maskeli
    Task SendSelfPhoneChangedAsync(SelfContactChangedEmail email, CancellationToken cancellationToken = default);

    // ---------- ABONELİK E-POSTALARI (uygulama sahibi O2) ----------
    // Şirketin müdürlerine: "Şirketinizin Atria hesabı askıya alındı" (elle ya da ek süre bitince otomatik)
    Task SendCompanySuspendedAsync(CompanySuspendedEmail email, CancellationToken cancellationToken = default);

    // Şirketin müdürlerine: "Atria aboneliğiniz 7 gün sonra / yarın / bugün bitiyor" (gece işi)
    Task SendSubscriptionExpiringAsync(SubscriptionExpiringEmail email, CancellationToken cancellationToken = default);

    // ---------- SİSTEM DURUMU (Yönetim paneli Y1) ----------
    // Uygulama sahibine: "LiveKit cevap vermiyor" / "yeniden çalışıyor". Kuyruğa GİRMEZ: kuyruk da veritabanında,
    // bozulan veritabanıysa uyarı hiç gitmezdi (SystemHealthMonitor doğrudan çağırır).
    Task SendServiceAlertAsync(ServiceAlertEmail email, CancellationToken cancellationToken = default);


    // Uygulama sahibine: saldırı uyarısı (Yönetim paneli Y2). Kuyrukla gider (SecurityAlertNotifier).
    Task SendSecurityAlertAsync(SecurityAlertEmail email, CancellationToken cancellationToken = default);


    // Uygulama sahibine: yapay zekâ sorunu (yedek model devrede, bakiye bitti, çalışmıyor). Kuyrukla gider (AiOwnerNotifier).
    Task SendAiAlertAsync(AiAlertEmail email, CancellationToken cancellationToken = default);


    // Uygulama sahibine: yapay zekâ harcaması (%80, sınır doldu, birden arttı, toplam sınır). Kuyrukla gider (AiLimitAlerter).
    Task SendAiLimitAsync(AiLimitEmail email, CancellationToken cancellationToken = default);


    // ---------- DESTEK TALEPLERİ (D2) ----------
    // Uygulama sahibine: yeni talep var ya da müşteri cevap yazdı. Mesajın içeriği yazmaz.
    Task SendSupportWaitingAsync(SupportWaitingEmail email, CancellationToken cancellationToken = default);

    // Talebi açan müdüre ya da İK'ya: cevaplandı, çözüldü. Cevabın içeriği yazmaz.
    Task SendSupportUpdatedAsync(SupportUpdatedEmail email, CancellationToken cancellationToken = default);

    // Giriş yapamayana: cevabın METNİ. Kuyruğa doğrudan GİRMEZ: metin Hangfire'da saklanmasın (SupportAnswerEmailJob çağırır).
    Task SendSupportAnswerAsync(SupportAnswerEmail email, CancellationToken cancellationToken = default);

}


// Telefon ve e-posta değişikliği e-postalarının verileri (hepsi ekrana hazır metin).

// Doğrulama kodu e-postasının verileri. Kod sadece bu e-postanın içinde durur; hiçbir yerde saklanmaz.
public record VerificationCodeEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string Code,               // "482913"
    string PurposeText,        // "E-posta değiştirme (yeni adres)"
    int LifetimeMinutes);      // 3

// Kişinin Profilim'den KENDİ yaptığı e-posta (P6) ve telefon (P7) değişikliği e-postalarının verileri.
public record SelfContactChangedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string NewValueText,       // Maskeli yeni değer: "ah***@abcyazilim.com" ya da "0533 *** ** 60"
    string ChangedAtText,      // "18 Aralık 2026, 20:45" (Türkiye saati)
    string IpAddressText,
    string DeviceText,
    string? ReportLinkToken = null);   // "Bu işlemi ben yapmadım" bileti (P8); boşsa düğme Atria'ya götürür

// Şifre sıfırlandı (P4) ve şifre değiştirildi (P5) e-postalarının verileri (hepsi ekrana hazır metin).
public record PasswordChangedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string ChangedAtText,      // "18 Aralık 2026, 17:40" (Türkiye saati)
    string IpAddressText,      // "88.241.12.7" ya da "Bilinmiyor"
    string DeviceText,         // "Chrome · Windows" ya da "Bilinmiyor"
    string? ReportLinkToken = null);   // "Bu işlemi ben yapmadım" bileti (P8)

public record ContactChangedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string NewValueText,       // Maskeli yeni değer: "0533 *** ** 60" ya da "ah***@abcyazilim.com"
    string ChangedAtText,      // "18 Aralık 2026, 14:52" (Türkiye saati)
    string ActorName,          // Değiştiren: "Gül Kara"
    string ActorRole,          // Türkçe: "İnsan Kaynakları"
    string? ReportLinkToken = null,    // "Bu işlemi ben yapmadım" bileti (P8); yeni adrese giden e-postada boş
    string? EffectiveAtText = null);   // Sadece müdürün bekleyen numarasında: "24 Aralık 2026, 14:10"


// Hesap kilitlendi e-postasının verileri (hepsi ekrana hazır metin; LeaveEmail'deki açıklama burada da geçerli).
public record AccountLockedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string AttemptCountText,   // "5"
    string LockedAtText,       // "17 Aralık 2026, 14:17" (Türkiye saati)
    string UnlocksAtText,      // "14:32"
    string IpAddressText,      // "88.241.12.7" ya da "Bilinmiyor"
    string DeviceText,         // "Chrome · Windows" ya da "Bilinmiyor"
    string? ReportLinkToken = null);   // "Bu işlemi ben yapmadım" bileti (P8)

// "Şifreniz doğru girildi ama kod doğrulanamadı" e-postasının verileri (iki adımlı giriş; hepsi ekrana hazır metin).
public record LoginCodeFailedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string AttemptedAtText,    // "23 Aralık 2026, 11:42" (Türkiye saati)
    string IpAddressText,
    string DeviceText,
    string? ReportLinkToken = null);   // "Bu işlemi ben yapmadım" bileti (P8)

// "Yedek kodla giriş yapıldı" e-postasının verileri (uygulama sahibi; hepsi ekrana hazır metin). Kodun kendisi yazılmaz.
public record BackupCodeUsedEmail(
    string ToEmail,
    string ToName,
    string RemainingText,      // "9"
    string UsedAtText,         // "23 Aralık 2026, 12:42" (Türkiye saati)
    string IpAddressText,
    string DeviceText);


// "<kişi> hesabını güvenliğe aldı" e-postasının verileri (kime gittiği: Audience; hepsi ekrana hazır metin).
public record AccountSecuredEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string PersonName,         // Hesabını güvenliğe alan kişi: "Ahmet Yılmaz"
    string ReportNumber,       // "K-2026-018502" (işlem kaydı numarası; kişi İK ile görüşürken söyler)
    string SecuredAtText,      // "18 Aralık 2026, 14:32" (Türkiye saati)
    string SourceTitle,        // Bağlantının geldiği e-posta: "Şifreniz değiştirildi"
    string IpAddressText,
       string DeviceText,
    AccountSecuredAudience Audience = AccountSecuredAudience.Staff);

// E-postayı okuyana göre "Yapmanız gerekenler" notu ve düğme değişir
public enum AccountSecuredAudience
{
    Staff = 0,               // İK ve müdür: bir çalışan güvenliğe aldı, geçici şifreyi siz gönderirsiniz
    StaffAboutManager = 1,   // İK: müdür güvenliğe aldı, hesabı Atria açar
    PlatformOwner = 2        // Uygulama sahibi: müdür güvenliğe aldı, hesabı siz açarsınız
}


// "Atria hesabınız hazır" e-postasının verileri ("Yeni şirket kur" tasarımındaki e-posta).
public record LoginCredentialsEmail(
    string ToEmail,
    string FullName,           // "Oğuz Nalbant"
    string CompanyName,        // "Nova Muhasebe"
    string CompanyCode,        // "NOV-8862"
    string LoginName,          // "oguz.nalbant"
    string TemporaryPassword); // 12 karakter, otomatik üretilmiş

// İzin e-postalarının ortak verileri. Bütün alanlar EKRANA HAZIR metin: şablon hiçbir şey hesaplamaz.
// Neden hazır metin? Bu nesne Hangfire kuyruğunda JSON olarak saklanır; düz metin her sürümde sorunsuz
// saklanıp geri okunur (DateOnly, enum gibi tipler JSON çeviricisine göre farklı davranabilir).
public record LeaveEmail(
    string ToEmail,
    string ToName,             // Selamlamadaki ad: "Merhaba Gül Kara,"
    string CompanyName,        // Alt bilgideki şirket adı
    string EmployeeName,       // Talep sahibi: "Ahmet Yılmaz"
    string LeaveTypeName,      // "Yıllık izin"
    string DateRange,          // "15 Mart 2027 – 19 Mart 2027" ya da "15 Mart 2027 (sabah)"
    string DaysText,           // "5 iş günü", "0,5 iş günü"
    string? Reason,            // Çalışanın açıklaması
    string? ActorName,         // Kararı veren (onay ve ret e-postalarında): "Zeynep Arslan"
    string? ActorRole,         // Kararı verenin o anki rolü, Türkçe: "Departman yöneticisi"
    string? Note);             // Onay notu ya da ret gerekçesi


// Bakiye düzeltmesi ve yıllık hak değişikliği e-postalarının verileri (hepsi ekrana hazır metin).
public record LeaveBalanceEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string YearText,       // "2027" ya da "2027 yılından itibaren"
    string ChangeText,     // "+3 iş günü" ya da "14 → 20 iş günü"
    string ResultText,     // "11 iş günü" (güncel kalan) ya da "20 iş günü" (yeni yıllık hak)
    string ActorName,      // Değişikliği yapan: "Gül Kara"
    string ActorRole,      // Türkçe: "İnsan Kaynakları"
    string Reason);

// "Şirketinizin Atria hesabı askıya alındı" e-postasının verileri (hepsi ekrana hazır metin).
// Uygulama sahibinin notu buraya girmez: sadece onun ekranında görünür.
public record CompanySuspendedEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    string ReasonText,         // "Ödeme yapılmadı", "Abonelik süresi doldu"
    string SuspendedAtText);   // "19 Aralık 2026, 14:32" (Türkiye saati)

// "Atria aboneliğiniz bitiyor" e-postasının verileri (hepsi ekrana hazır metin).
public record SubscriptionExpiringEmail(
    string ToEmail,
    string ToName,
    string CompanyName,
    bool IsTrial,              // Deneme paketinde "deneme süreniz", diğerlerinde "aboneliğiniz"
    string PlanText,           // "Deneme", "Standart"
    string WhenText,           // "7 gün sonra", "yarın", "bugün"
    string EndDateText,        // "10 Ocak 2027"
    string SuspendsOnText);    // "18 Ocak 2027": ek süre bitince askıya alınacağı gün

// Sistem durumu uyarısının verileri (hepsi ekrana hazır metin).
public record ServiceAlertEmail(
    string ToEmail,
    bool IsRecovered,          // false: cevap vermiyor, true: yeniden çalışıyor
    string ServiceName,        // "Görüntülü toplantı (LiveKit)"
    string ImpactText,         // "Toplantılar ve görüntülü aramalar açılamaz."
    string StartedAtText,      // "22 Aralık 2026, 14:10" (Türkiye saati)
    string? EndedAtText,       // Düzeldiyse
    string DurationText,       // "25 dakika"
    string ErrorText);         // Teknik hata: "Connection refused"


// Saldırı uyarısının verileri (hepsi ekrana hazır metin). Kişi adı ve kullanıcı adı bilerek yok.
public record SecurityAlertEmail(
    string ToEmail,
    string Title,              // "Birden çok hesap denendi"
    string RuleText,           // "Aynı IP adresinden 5 dakikada 3 ya da daha çok farklı hesaba giriş denendi."
    string? SummaryText,       // "Son 5 dakikada 4 başarısız giriş, 3 farklı hesap"
    string OccurredAtText,     // "22 Aralık 2026, 03:09" (Türkiye saati)
    string IpAddressText,      // "203.0.113.47"
    string CompanyText,        // "Kuzey Gıda A.Ş. (son denenen)" ya da "Belli değil"
    string ProtectionText);    // Atria'nın kendiliğinden yaptığı


// Yapay zekâ uyarısının verileri (hepsi ekrana hazır metin)
public record AiAlertEmail(
    string ToEmail,
    string Title,              // "Yedek model devreye girdi"
    string IntroText,          // "gpt-6.2-sol cevap vermedi. Toplantı özeti işi gpt-6-luna ile devam ediyor."
    string JobText,            // "Toplantı özeti"
    string ModelText,          // "gpt-6.2-sol"
    string OccurredAtText,     // "23 Aralık 2026, 14:20" (Türkiye saati)
    string WhatNowText);


// Yapay zekâ harcama uyarısının verileri (hepsi ekrana hazır metin)
public record AiLimitEmail(
    string ToEmail,
    string Title,              // "Kuzey Gıda A.Ş. yapay zekâ sınırını doldurdu"
    string IntroText,
    string CompanyText,        // Şirketin adı ya da "Bütün şirketler"
    string SpentText,          // "$25,10"
    string LimitText,          // "$25,00"
    string OccurredAtText,
    string WhatNowText);


// ---------- DESTEK TALEPLERİ (D2), hepsi ekrana hazır metin ----------

// Uygulama sahibine: cevap bekleyen talep
public record SupportWaitingEmail(
    string ToEmail,
    bool IsNew,                // false: müşteri var olan talebe cevap yazdı
    bool IsUrgent,
    string Number,             // "D-2026-000148"
    string Title,
    string TopicText,          // "Teknik sorun"
    string CompanyText,        // "ABC Yazılım A.Ş." ya da "Belli değil"
    string OpenerText,         // "Selim Ertürk · Müdür" ya da "Murat Kuzey · Kimliği doğrulanmadı"
    string WrittenAtText,      // "23 Aralık 2026, 00:20" (Türkiye saati)
    string TicketId);          // Düğmenin adresi için

// Talebi açana: cevaplandı ve/ya çözüldü
public record SupportUpdatedEmail(
    string ToEmail,
    string ToName,
    bool HasReply,             // Atria cevap yazdı
    bool IsResolved,
    bool IsAutomatic,          // 7 gün cevap gelmediği için kendiliğinden çözüldü
    string Number,
    string Title,
    string UpdatedAtText,
    string? ReopensUntilText,  // Çözüldüyse: bu ana kadar yazılırsa yeniden açılır
    string TicketId);

// Giriş yapamayana: cevabın kendisi
public record SupportAnswerEmail(
    string ToEmail,
    string ToName,
    string Number,
    string AnsweredAtText,
    string AnswerText);

