using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Constants;

// İşlem kaydının bütün olayları TEK yerde (RoleNames mantığı): kodun hiçbir yerinde olay kodu elle yazılmaz.
// Veritabanında kod, kategori ve önem durur; ekrandaki başlık buradan okunur.
// Kod biçimi "alan.olay" (GitHub'daki "repo.create" gibi): filtre, Excel ve API için sabit, başlık ise okunur metin.
// Kararlar: proje notları, "İşlem kaydı kararları (17 Aralık 2026)". Olaylar ilgili adımda kullanılmaya başlar (2, 3a, 3b, 3c).
public static class AuditEvents
{
    // ---------- KİŞİLER ----------
    public static readonly AuditEventDefinition DraftCreated = new("people.draft_created", AuditCategory.People, AuditSeverity.Info, "Kişi taslağı oluşturuldu");
    public static readonly AuditEventDefinition AccountActivated = new("people.account_activated", AuditCategory.People, AuditSeverity.Info, "Hesap açıldı");
    public static readonly AuditEventDefinition WorkInfoChanged = new("people.work_info_changed", AuditCategory.People, AuditSeverity.Info, "İş bilgileri değiştirildi");
    public static readonly AuditEventDefinition PersonalInfoChanged = new("people.personal_info_changed", AuditCategory.People, AuditSeverity.Info, "Kişisel bilgiler değiştirildi");
    public static readonly AuditEventDefinition PersonDepartmentChanged = new("people.department_changed", AuditCategory.People, AuditSeverity.Info, "Departmanı değiştirildi");
    public static readonly AuditEventDefinition AccountClosed = new("people.account_closed", AuditCategory.People, AuditSeverity.Important, "Hesap kapatıldı");
    public static readonly AuditEventDefinition AccountReopened = new("people.account_reopened", AuditCategory.People, AuditSeverity.Important, "Hesap yeniden açıldı");
    public static readonly AuditEventDefinition TemporaryPasswordResent = new("people.temporary_password_resent", AuditCategory.People, AuditSeverity.Important, "Geçici şifre yeniden gönderildi");
    public static readonly AuditEventDefinition DocumentUploaded = new("people.document_uploaded", AuditCategory.People, AuditSeverity.Info, "Özlük belgesi yüklendi");
    public static readonly AuditEventDefinition PhotoChanged = new("people.photo_changed", AuditCategory.People, AuditSeverity.Info, "Profil fotoğrafı değiştirildi");
    public static readonly AuditEventDefinition DocumentDeleted = new("people.document_deleted", AuditCategory.People, AuditSeverity.Important, "Özlük belgesi silindi");

    // ---------- DEPARTMANLAR ----------
    public static readonly AuditEventDefinition DepartmentCreated = new("departments.created", AuditCategory.Departments, AuditSeverity.Info, "Departman oluşturuldu");
    public static readonly AuditEventDefinition DepartmentUpdated = new("departments.updated", AuditCategory.Departments, AuditSeverity.Info, "Departman güncellendi");
    public static readonly AuditEventDefinition DepartmentDeleted = new("departments.deleted", AuditCategory.Departments, AuditSeverity.Important, "Departman silindi");
    public static readonly AuditEventDefinition DepartmentManagerChanged = new("departments.manager_changed", AuditCategory.Departments, AuditSeverity.Important, "Departman yöneticisi değiştirildi");

    // ---------- ŞİRKET AYARLARI ----------
    public static readonly AuditEventDefinition CompanySettingsChanged = new("company.settings_changed", AuditCategory.CompanySettings, AuditSeverity.Info, "Şirket bilgileri değişti");
    public static readonly AuditEventDefinition LeaveSettingsChanged = new("company.leave_settings_changed", AuditCategory.CompanySettings, AuditSeverity.Info, "İzin ayarları değişti");
    public static readonly AuditEventDefinition ReportSettingsChanged = new("company.report_settings_changed", AuditCategory.CompanySettings, AuditSeverity.Info, "Rapor ayarları değişti");
    public static readonly AuditEventDefinition LogoChanged = new("company.logo_changed", AuditCategory.CompanySettings, AuditSeverity.Info, "Şirket logosu değişti");
    public static readonly AuditEventDefinition LogoRemoved = new("company.logo_removed", AuditCategory.CompanySettings, AuditSeverity.Info, "Şirket logosu kaldırıldı");
    public static readonly AuditEventDefinition AuditLogsCleanedUp = new("audit.retention_cleanup", AuditCategory.CompanySettings, AuditSeverity.Info, "Süresi dolan işlem kayıtları silindi");


    // Mesajların saklanması: mesajın metni ve sahibi hiçbir kayda yazılmaz
    public static readonly AuditEventDefinition MessageRetentionChanged = new("company.message_retention_changed", AuditCategory.CompanySettings, AuditSeverity.Important, "Mesaj saklama süresi değiştirildi");
    public static readonly AuditEventDefinition MessageRetentionChangeCancelled = new("company.message_retention_cancelled", AuditCategory.CompanySettings, AuditSeverity.Info, "Süre değişikliğinden vazgeçildi");
    public static readonly AuditEventDefinition MessageDeletionPaused = new("company.message_deletion_paused", AuditCategory.CompanySettings, AuditSeverity.Important, "Mesaj silme durduruldu");
    public static readonly AuditEventDefinition MessageDeletionResumed = new("company.message_deletion_resumed", AuditCategory.CompanySettings, AuditSeverity.Important, "Mesaj silme yeniden açıldı");
    public static readonly AuditEventDefinition ExpiredMessagesDeleted = new("company.expired_messages_deleted", AuditCategory.CompanySettings, AuditSeverity.Info, "Süresi dolan mesajlar silindi");


    // Uygulama sahibi şirketi kurdu (O1). Yeni şirketin ilk kaydı; işlemi yapan "Atria" görünür.
    public static readonly AuditEventDefinition CompanyCreated = new("company.created", AuditCategory.CompanySettings, AuditSeverity.Important, "Şirket kuruldu");
    // Uygulama sahibinin şirketler ekranı (O2). Hepsi şirketin içine yazılır; yapan "Atria" (otomatik askıda "Atria (otomatik)").
    public static readonly AuditEventDefinition CompanyIdentityChanged = new("company.identity_changed", AuditCategory.CompanySettings, AuditSeverity.Info, "Şirket kimliği değişti");
    public static readonly AuditEventDefinition CompanySubscriptionChanged = new("company.subscription_changed", AuditCategory.CompanySettings, AuditSeverity.Important, "Abonelik değişti");
    public static readonly AuditEventDefinition CompanySuspended = new("company.suspended", AuditCategory.CompanySettings, AuditSeverity.Critical, "Şirket askıya alındı");
    public static readonly AuditEventDefinition CompanyReactivated = new("company.reactivated", AuditCategory.CompanySettings, AuditSeverity.Important, "Şirket askıdan çıkarıldı");
    public static readonly AuditEventDefinition ManagerCredentialsResent = new("company.manager_credentials_resent", AuditCategory.People, AuditSeverity.Important, "Müdürün giriş bilgileri yeniden gönderildi");

    // Destek talepleri (D2)
    public static readonly AuditEventDefinition SupportTicketOpened = new("support.ticket_opened", AuditCategory.CompanySettings, AuditSeverity.Info, "Destek talebi açıldı");
    public static readonly AuditEventDefinition SupportTicketsCleanedUp = new("support.retention_cleanup", AuditCategory.CompanySettings, AuditSeverity.Info, "Süresi dolan destek talepleri silindi");

    // ---------- İZİNLER VE TATİLLER ----------
    public static readonly AuditEventDefinition LeaveApproved = new("leaves.approved", AuditCategory.Leaves, AuditSeverity.Info, "İzin onaylandı");
    public static readonly AuditEventDefinition LeaveRejected = new("leaves.rejected", AuditCategory.Leaves, AuditSeverity.Info, "İzin reddedildi");
    public static readonly AuditEventDefinition LeaveCancelled = new("leaves.cancelled", AuditCategory.Leaves, AuditSeverity.Info, "İzin iptal edildi");
    public static readonly AuditEventDefinition LeaveShortened = new("leaves.shortened", AuditCategory.Leaves, AuditSeverity.Important, "İzin kısaltıldı");
    public static readonly AuditEventDefinition LeaveBalanceAdjusted = new("leaves.balance_adjusted", AuditCategory.Leaves, AuditSeverity.Important, "İzin bakiyesi düzeltildi");
    public static readonly AuditEventDefinition HolidayCreated = new("holidays.created", AuditCategory.Leaves, AuditSeverity.Info, "Tatil eklendi");
    public static readonly AuditEventDefinition HolidayUpdated = new("holidays.updated", AuditCategory.Leaves, AuditSeverity.Info, "Tatil değiştirildi");
    public static readonly AuditEventDefinition HolidayDeleted = new("holidays.deleted", AuditCategory.Leaves, AuditSeverity.Info, "Tatil silindi");
    public static readonly AuditEventDefinition TurkeyHolidaysAdded = new("holidays.turkey_added", AuditCategory.Leaves, AuditSeverity.Info, "Resmî tatiller eklendi");

    // ---------- GÖRÜNTÜLEME VE İNDİRME ----------
    public static readonly AuditEventDefinition EmployeeDocumentViewed = new("documents.viewed", AuditCategory.Viewing, AuditSeverity.Important, "Özlük belgesi açıldı");
    public static readonly AuditEventDefinition LeaveDocumentViewed = new("leaves.document_viewed", AuditCategory.Viewing, AuditSeverity.Important, "İzin belgesi açıldı");
    public static readonly AuditEventDefinition PersonReportViewed = new("reports.person_viewed", AuditCategory.Viewing, AuditSeverity.Info, "Kişi raporu açıldı");
    public static readonly AuditEventDefinition PersonReportDownloaded = new("reports.person_pdf", AuditCategory.Viewing, AuditSeverity.Info, "Kişi raporu indirildi");
    public static readonly AuditEventDefinition CompanyReportPdfDownloaded = new("reports.company_pdf", AuditCategory.Viewing, AuditSeverity.Info, "Şirket raporu PDF indirildi");
    public static readonly AuditEventDefinition CompanyReportExcelDownloaded = new("reports.company_excel", AuditCategory.Viewing, AuditSeverity.Info, "Şirket raporu Excel indirildi");
    public static readonly AuditEventDefinition LeaveLedgerDownloaded = new("reports.leave_ledger", AuditCategory.Viewing, AuditSeverity.Info, "İzin defteri indirildi");
    public static readonly AuditEventDefinition PeopleListExported = new("people.list_excel", AuditCategory.Viewing, AuditSeverity.Info, "Kişiler listesi indirildi");
    public static readonly AuditEventDefinition MeetingHistoryExported = new("meetings.history_excel", AuditCategory.Viewing, AuditSeverity.Info, "Toplantı kayıtları indirildi");


    // Toplantı özeti: içeriği kayda yazılmaz
    public static readonly AuditEventDefinition MeetingSummaryEdited = new("meetings.summary_edited", AuditCategory.Viewing, AuditSeverity.Info, "Toplantı özeti düzeltildi");
    public static readonly AuditEventDefinition MeetingSummaryShared = new("meetings.summary_shared", AuditCategory.Viewing, AuditSeverity.Info, "Toplantı özeti paylaşıldı");

    public static readonly AuditEventDefinition AuditLogExported = new("audit.excel", AuditCategory.Viewing, AuditSeverity.Info, "İşlem kaydı indirildi");

    // ---------- GÜVENLİK ----------
    public static readonly AuditEventDefinition LoginSucceeded = new("auth.login_succeeded", AuditCategory.Security, AuditSeverity.Info, "Giriş yapıldı");
    public static readonly AuditEventDefinition LoginFailed = new("auth.login_failed", AuditCategory.Security, AuditSeverity.Info, "Başarısız giriş");
    public static readonly AuditEventDefinition AccountLocked = new("auth.account_locked", AuditCategory.Security, AuditSeverity.Important, "Hesap kilitlendi");
    public static readonly AuditEventDefinition AccountUnlocked = new("auth.account_unlocked", AuditCategory.Security, AuditSeverity.Info, "Hesap kilidi açıldı");
    public static readonly AuditEventDefinition FailedLoginBurst = new("auth.failed_login_burst", AuditCategory.Security, AuditSeverity.Critical, "Yoğun başarısız giriş",
    "Aynı IP adresinden 5 dakikada 10'dan fazla başarısız giriş.");
    public static readonly AuditEventDefinition MultiAccountAttempt = new("auth.multi_account_attempt", AuditCategory.Security, AuditSeverity.Critical, "Birden çok hesap denendi",
    "Aynı IP adresinden 5 dakikada 3 ya da daha çok farklı hesaba giriş denendi.");
    public static readonly AuditEventDefinition RefreshTokenReused = new("auth.refresh_token_reused", AuditCategory.Security, AuditSeverity.Critical, "Kullanılmış oturum anahtarı tekrar denendi",
    "Daha önce kullanılmış bir oturum anahtarı tekrar gönderildi; anahtar çalınmış olabilir, hesabın bütün oturumları kapatıldı.");

    public static readonly AuditEventDefinition InitialPasswordSet = new("auth.initial_password_set", AuditCategory.Security, AuditSeverity.Info, "İlk şifre belirlendi");
    public static readonly AuditEventDefinition InvalidToken = new("auth.invalid_token", AuditCategory.Security, AuditSeverity.Important, "Geçersiz oturum anahtarı");
    public static readonly AuditEventDefinition Forbidden = new("security.forbidden", AuditCategory.Security, AuditSeverity.Important, "Yetkisiz işlem denemesi");
    public static readonly AuditEventDefinition RateLimited = new("security.rate_limited", AuditCategory.Security, AuditSeverity.Important, "İstek sınırına takıldı");
    // Cloudflare Turnstile (işlem kaydı 5b): giriş, Şifremi unuttum ya da güvenliğe alma onayı bot doğrulamasından geçemedi
    public static readonly AuditEventDefinition BotCheckFailed = new("security.bot_check_failed", AuditCategory.Security, AuditSeverity.Important, "Bot doğrulaması geçilemedi");


    public static readonly AuditEventDefinition PasswordChanged = new("account.password_changed", AuditCategory.Security, AuditSeverity.Important, "Şifre değiştirildi");
    public static readonly AuditEventDefinition EmailChanged = new("account.email_changed", AuditCategory.Security, AuditSeverity.Important, "E-posta adresi değiştirildi");
    public static readonly AuditEventDefinition PhoneChanged = new("account.phone_changed", AuditCategory.Security, AuditSeverity.Important, "Telefon numarası değiştirildi");


    // Müdürün numarasını İK değiştirdi: 24 saat sonra geçerli olur
    public static readonly AuditEventDefinition PhoneChangeScheduled = new("account.phone_change_scheduled", AuditCategory.Security, AuditSeverity.Critical, "Müdürün telefonu değiştirilmek istendi",
    "Müdürün telefon numarası başka biri tarafından değiştirildi; yeni numara 24 saat sonra geçerli olur, müdür bu sürede iptal edebilir.");
    public static readonly AuditEventDefinition PhoneChangeCancelled = new("account.phone_change_cancelled", AuditCategory.Security, AuditSeverity.Important, "Telefon değişikliği iptal edildi");

    // İki adımlı giriş: Profilim'den güvenilen cihaz kaldırıldı (tek ya da hepsi)
    public static readonly AuditEventDefinition TrustedDeviceRemoved = new("account.trusted_device_removed", AuditCategory.Security, AuditSeverity.Info, "Güvenilen cihaz kaldırıldı");

    // Yedek kodlar (uygulama sahibi)
    public static readonly AuditEventDefinition BackupCodesCreated = new("account.backup_codes_created", AuditCategory.Security, AuditSeverity.Important, "Yedek kodlar oluşturuldu");
    public static readonly AuditEventDefinition BackupCodeUsed = new("auth.backup_code_used", AuditCategory.Security, AuditSeverity.Important, "Yedek kodla giriş yapıldı");

    // Yapay zekâ ayarları (uygulama sahibi)
    public static readonly AuditEventDefinition AiApiKeyChanged = new("ai.api_key_changed", AuditCategory.Security, AuditSeverity.Important, "Yapay zekâ anahtarı değişti");
    public static readonly AuditEventDefinition AiModelChanged = new("ai.model_changed", AuditCategory.Security, AuditSeverity.Important, "Yapay zekâ modeli değişti");

    public static readonly AuditEventDefinition AiLimitsChanged = new("ai.limits_changed", AuditCategory.Security, AuditSeverity.Important, "Yapay zekâ sınırları değişti");

    // Yapay zekâ, şirketin kendi kaydında (müdür okur: tutar yazılmaz)
    public static readonly AuditEventDefinition AiStateChanged = new("ai.state_changed", AuditCategory.CompanySettings, AuditSeverity.Important, "Yapay zekâ durumu değişti");
    public static readonly AuditEventDefinition AiExtraGranted = new("ai.extra_granted", AuditCategory.CompanySettings, AuditSeverity.Info, "Ek yapay zekâ hakkı verildi");
    public static readonly AuditEventDefinition AiConsentChanged = new("ai.consent_changed", AuditCategory.CompanySettings, AuditSeverity.Important, "Yapay zekâ onayı değişti");


    // Doğrulama kodları (Profilim P3)
    public static readonly AuditEventDefinition VerificationFailed = new("auth.verification_failed", AuditCategory.Security, AuditSeverity.Important, "Doğrulama kodu hakkı bitti",
    "Bir doğrulama kodu 5 kez yanlış girildi; kod geçersiz sayıldı.");
    public static readonly AuditEventDefinition SmsLimitReached = new("security.sms_limit_reached", AuditCategory.Security, AuditSeverity.Important, "SMS gönderim sınırına ulaşıldı",
    "Bir hesaba saatte 5 ya da günde 10 doğrulama SMS'i gönderildi; yeni kod gönderilmedi.");
    public static readonly AuditEventDefinition SmsPumpingSuspected = new("auth.sms_pumping_suspected", AuditCategory.Security, AuditSeverity.Critical, "Şüpheli doğrulama kodu istekleri",
    "Aynı IP adresinden 10 dakikada 3 ya da daha çok farklı hesaba doğrulama kodu istendi; SMS kredisi tüketilmeye çalışılıyor olabilir.");


    // Şifremi unuttum (Profilim P4)
    public static readonly AuditEventDefinition PasswordResetRequested = new("auth.password_reset_requested", AuditCategory.Security, AuditSeverity.Info, "Şifre sıfırlama kodu gönderildi");
    public static readonly AuditEventDefinition PasswordReset = new("auth.password_reset", AuditCategory.Security, AuditSeverity.Important, "Şifre sıfırlandı");


    // Bu işlemi ben yapmadım (Profilim P8)
    public static readonly AuditEventDefinition SuspiciousActivityReported = new("auth.suspicious_activity_reported", AuditCategory.Security, AuditSeverity.Critical, "Hesap güvenliğe alındı",
      "Kişi bir güvenlik e-postasındaki \"Bu işlemi ben yapmadım\" bağlantısıyla hesabını güvenliğe aldı; bütün oturumları kapatıldı, hesap yeniden açılana kadar giriş kapalı.");
    // Hepsi bir arada (kodla arama ve ileride Angular'a olay listesi vermek için).
    // DİKKAT: Bu liste yukarıdaki alanlardan SONRA yazılmalı; statik alanlar yukarıdan aşağıya sırayla dolar.
    public static readonly IReadOnlyList<AuditEventDefinition> All =
    [
        DraftCreated, AccountActivated, WorkInfoChanged, PersonalInfoChanged, PersonDepartmentChanged, AccountClosed, AccountReopened,
        TemporaryPasswordResent, PhotoChanged, DocumentUploaded, DocumentDeleted,
        DepartmentCreated, DepartmentUpdated, DepartmentDeleted, DepartmentManagerChanged,
        CompanySettingsChanged, LeaveSettingsChanged, ReportSettingsChanged, LogoChanged, LogoRemoved, AuditLogsCleanedUp, CompanyCreated,
        MessageRetentionChanged, MessageRetentionChangeCancelled, MessageDeletionPaused, MessageDeletionResumed, ExpiredMessagesDeleted,
        CompanyIdentityChanged, CompanySubscriptionChanged, CompanySuspended, CompanyReactivated, ManagerCredentialsResent,
        SupportTicketOpened, SupportTicketsCleanedUp,
        LeaveApproved, LeaveRejected, LeaveCancelled, LeaveShortened, LeaveBalanceAdjusted,
        HolidayCreated, HolidayUpdated, HolidayDeleted, TurkeyHolidaysAdded,
        EmployeeDocumentViewed, LeaveDocumentViewed, PersonReportViewed, PersonReportDownloaded,
        CompanyReportPdfDownloaded, CompanyReportExcelDownloaded, LeaveLedgerDownloaded, PeopleListExported, MeetingHistoryExported, AuditLogExported,
        MeetingSummaryEdited, MeetingSummaryShared,
        LoginSucceeded, LoginFailed, AccountLocked, AccountUnlocked, FailedLoginBurst, MultiAccountAttempt,
        InitialPasswordSet, InvalidToken, RefreshTokenReused, Forbidden, RateLimited, BotCheckFailed,
        PasswordChanged, EmailChanged, PhoneChanged, PhoneChangeScheduled, PhoneChangeCancelled, TrustedDeviceRemoved, BackupCodesCreated, BackupCodeUsed,
        AiApiKeyChanged, AiModelChanged, AiLimitsChanged, AiStateChanged, AiExtraGranted, AiConsentChanged,
        VerificationFailed, SmsLimitReached, SmsPumpingSuspected,
        PasswordResetRequested, PasswordReset,
        SuspiciousActivityReported
    ];


    private static readonly Dictionary<string, AuditEventDefinition> ByCode = All.ToDictionary(e => e.Code);

    // Veritabanındaki koddan tanımı bulur (ekrandaki başlık için). Bilinmeyen kod: null (eski bir olay kaldırılmışsa).
    public static AuditEventDefinition? Find(string code)
    {
        return ByCode.GetValueOrDefault(code);
    }
}