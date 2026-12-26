using ATRIA.Application.Behaviors;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Jobs;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Calls.Jobs;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Application.Features.Companies.Jobs;
using ATRIA.Application.Features.Companies.Services;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Leaves.Jobs;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.MeetingMemories.Jobs;
using ATRIA.Application.Features.MeetingMemories.Services;
using ATRIA.Application.Features.MeetingNotes.Jobs;
using ATRIA.Application.Features.MeetingNotes.Services;
using ATRIA.Application.Features.Meetings.Jobs;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Application.Features.MeetingSummaries.Jobs;
using ATRIA.Application.Features.MeetingSummaries.Services;
using ATRIA.Application.Features.MessageRetention.Jobs;
using ATRIA.Application.Features.MessageRetention.Services;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Application.Features.Notifications.Jobs;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.Office.Jobs;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Application.Features.People.Jobs;
using ATRIA.Application.Features.People.Services;
using ATRIA.Application.Features.Reports.Jobs;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Application.Features.SecurityMonitoring.Services;
using ATRIA.Application.Features.Support.Jobs;
using ATRIA.Application.Features.Support.Services;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Application.Options;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Application.Extensions;

// Application katmanının servislerini DI'a kaydeder. Program.cs'ten tek satırla çağrılır.
public static class ServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Bu projenin (Application) derlenmiş hali. MediatR, AutoMapper ve FluentValidation
        // handler'ları, profilleri ve validator'ları bunun içinde arayıp bulacak.
        var assembly = typeof(ServiceRegistration).Assembly;

        // ---------- MEDIATR ----------
        services.AddMediatR(cfg =>
        {
            // Lisans anahtarı Secrets.json'dan okunuyor. Yoksa MediatR yine çalışır ama loga uyarı yazar.
            cfg.LicenseKey = configuration["LuckyPenny:MediatRLicenseKey"];

            // Application içindeki bütün handler'ları bul ve kaydet. Yeni handler eklediğinde buraya dokunmazsın.
            cfg.RegisterServicesFromAssembly(assembly);

            // Behavior'lar. SIRA ÖNEMLİ: ilk eklenen en dışta çalışır (soğanın dış katmanı).
            // Logging dışta: validasyon hatası da dahil her isteğin süresini ve sonucunu görür.
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        // ---------- AUTOMAPPER ----------
        // Application içindeki bütün Profile sınıflarını bulur (DepartmentProfile gibi).
        services.AddAutoMapper(cfg =>
        {
            cfg.LicenseKey = configuration["LuckyPenny:AutoMapperLicenseKey"];
        }, assembly);

        // ---------- FLUENTVALIDATION ----------
        // Application içindeki bütün validator'ları bulur ve kaydeder.
        services.AddValidatorsFromAssembly(assembly);
        // Mesaj sonucu üreticisi (şifre çözme + tepkiler + dosyalar). Birden fazla handler kullanıyor.
        services.AddScoped<MessageResultBuilder>();
        services.AddScoped<MessageRetentionService>();    // Mesajların saklanma süresi: yükleme, kaydetme, sayım
        services.AddScoped<MessageRetentionJob>();        // Her gece 03:00: süresi dolan mesajları sil


        // İzin bakiyesi hesabı. Talep oluşturma, bakiye ekranı ve İK ekranı kullanıyor.
        services.AddScoped<LeaveBalanceService>();

        // İzin onay akışının ortak parçaları. Scoped: içlerinde UserManager ve repository var (istek başına).
        services.AddScoped<LeaveApproverResolver>();      // "Talep kimin onayında?" kuralı (yetki + bildirim)
        services.AddScoped<LeaveHistoryFactory>();        // Geçmiş satırı (işlemi yapanın o anki adı ve rolüyle)
        services.AddScoped<LeaveAdvisor>();               // İzin danışmanı: karar vermeden ve göndermeden önce bilinmesi gerekenler
        services.AddScoped<LeaveNotificationService>();   // Kime hangi e-posta, kimin ziline ne, kime canlı sinyal
        services.AddScoped<WaitingApprovalsNotifier>();   // Onaylayanın zili: "3 izin talebi onayını bekliyor"
        services.AddScoped<NotificationSender>();         // Zile bildirim yazan tek yer
        services.AddScoped<OwnerNotificationSender>();    // Uygulama sahibinin zili
        services.AddScoped<PersonNotifier>();             // Departman, ünvan, yöneticilik değişti; ekibe katılan ve ayrılan
        services.AddScoped<NotificationCleanupJob>();     // Her gece 02:15: 90 günü geçen bildirimleri sil

        services.AddScoped<DepartingEmployeeLeaves>();    // Hesap kapanınca bekleyen talepler ve başlamamış izinler iptal


        services.AddScoped<LeaveEntitlementService>();    // Yıllık hak değişikliği (gerekçe, kayıt)

        // Toplantı bildirimlerinde "kime gidecek?" kararı (gizli toplantı sadece davetlilere)
        services.AddScoped<MeetingNotificationService>();
        // Ekrandaki durumun hesabı ve yayını (İzinli dahil). Hub, Uzakta görevi, izin işlemleri ve gece işi kullanır.
        services.AddScoped<PresenceService>();

        // Hangfire'ın zamanlanmış işleri. Hangfire her çalıştırmada yeni bir kapsam açıp işi buradan alır.
        services.AddScoped<LeavePresenceJob>();   // Her gece 00:00: İzinli durumu değişenleri yayınla
        services.AddScoped<PublicHolidayJob>();   // Her yıl 1 Aralık: ertesi yılın sabit tatilleri

        services.AddScoped<CompanySubscriptionJob>();   // Her gece 01:00: abonelik uyarıları ve ek süresi biten şirketin askıya alınması (O2)

        services.AddScoped<MeetingAccessService>();   // Toplantı içi işlemlerin ortak yetki kontrolü
        services.AddScoped<MeetingCloser>();          // Toplantıyı bitiren tek yer (yönetici ya da otomatik)

        services.AddScoped<MeetingOwnershipService>();   // Yöneticiliğin el değiştirdiği tek yer

        services.AddScoped<MeetingOwnerReturnJob>();   // Yönetici koptuktan 60 sn sonra: dönmediyse yöneticilik sıradakine
        services.AddScoped<MeetingReconcileJob>();     // 10 dakikada bir: toplantıları LiveKit'le eşitle (kaçan webhook'lar)

        services.AddScoped<WorkTaskHistoryWriter>();     // Toplantı görevinin geçmişi (tutanak)


        // Görev onayı: "kim onaylar?" kuralı, onay/iade yetki kontrolü, bildirimler
        services.AddScoped<TaskApproverResolver>();
        services.AddScoped<TaskReviewAccess>();
        services.AddScoped<WorkTaskNotificationService>();


        // Toplantı geçmişi ve tutanak: bakan kişi + yetki, tutanağın hazırlanışı (panel ve PDF aynı içerik)
        services.AddScoped<MeetingHistoryAccess>();
        services.AddScoped<MeetingMinutesBuilder>();

        // Şirket logosunu dosyalara (Excel, PDF) gömmek için indirir
        services.AddScoped<CompanyLogoLoader>();


        // Birebir görüntülü arama: bitiren tek yer (not + oda + bildirim), bildirimler, 45 saniye yedek işi
        services.AddScoped<CallFinisher>();
        services.AddScoped<CallNotificationService>();
        services.AddScoped<CallRingTimeoutJob>();

        services.AddScoped<CallWebhookProcessor>();   // Arama odalarının LiveKit olayları (ayrıldı, oda kapandı)

        // Raporlar: aktiflik değişimlerini (aktif / uzakta / çıktı) yazan tek yer
        services.AddScoped<ActivityRecorder>();

        services.AddScoped<ActivityDaySummarizer>();   // Bir şirketin bir gününü özetler
        services.AddScoped<ActivitySummaryJob>();      // Her gece 00:30: dünü özetle, süresi dolanları sil
        services.AddScoped<ActivityPeriodLoader>();    // Bir dönemin aktiflik verisi (kişi kişi günler); raporların ortak hesabı
        services.AddScoped<PersonalReportBuilder>();   // Kişinin dönem raporu (Raporum, yöneticinin kişi raporu)
        services.AddScoped<CompanyReportBuilder>();    // Şirket raporu (müdür bütün şirket, departman yöneticisi kendi departmanı)
        services.AddScoped<PersonReportAccess>();      // Yöneticinin kişi raporunda kim kimi görür (rapor, PDF, kişi arama)


        services.AddScoped<CompanyReportAccess>();     // Şirket raporunda kim neyi görür (ekran, PDF, Excel)
        services.AddScoped<ReportPreparer>();          // PDF ve Excel'deki "Hazırlayan: ad (rol)"

        services.AddScoped<LeaveLedgerScope>();        // İzin defterinde İK ve müdürün kapsamı (tek kişi, departman, şirket)
        services.AddScoped<LeaveLedgerBuilder>();      // Yıllık izin defteri (PDF ve Excel'in verisi)


        services.AddScoped<IAuditLog, AuditLogWriter>();   // İşlem kaydına yazmanın tek yolu

        services.AddScoped<AuditPersonDescriber>();       // Kişi hedefli kayıtlarda "Taslak" ya da departman adı

        services.AddScoped<LoginAuditService>();           // Giriş denemelerinin kaydı, hesap kilidi ve kilit e-postası
        services.AddScoped<LoginAttemptMonitor>();         // Aynı IP'den yoğun deneme ve birden çok hesap uyarısı


        // İki adımlı giriş
        services.AddScoped<LoginTicketService>();          // Şifre ile kod arasındaki 10 dakikalık bilet
        services.AddScoped<LoginCodeService>();
        services.AddScoped<TrustedDeviceService>();        // "Bu cihaza 30 gün güven": verme, tanıma, kaldırma// Giriş kodunu gönderme ve doğrulama (SMS, istenirse e-posta)


        services.AddScoped<BackupCodeService>();           // Uygulama sahibinin yedek kodları: üretme, kullanma, durum
        services.AddScoped<BackupCodeUsedNotifier>();      // Yedek kodla giriş yapıldı e-postası


        services.AddScoped<LoginCompleter>();              // Oturumu açan tek yer: token'lar, son giriş, işlem kaydı
        services.AddScoped<LoginCodeAlertNotifier>();      // Kod 5 kez yanlış: hesap sahibine e-posta

        services.AddScoped<PendingPhoneChangeJob>();       // Müdürün bekleyen numarası 24 saat sonra geçerli olur (Hangfire gecikmeli iş)

        services.AddScoped<PersonContactChangeService>();  // Açılmış hesapta telefon ve e-posta değişikliği: güvenlik kaydı ve bilgi e-postaları
        services.AddScoped<SeatChecker>();                 // Açılacak hesaba yer var mı: departman kapasitesi, şirket sınırı
        services.AddScoped<TemporaryPasswordSetter>();     // Yeni geçici şifre, kilit açma
        services.AddScoped<EmployeeDocumentsReader>();     // Özlük dosyası listesi: İK'nın kişi sayfası ve Profilim (P9)


        // ---------- DOĞRULAMA KODLARI (Profilim P3) ----------
        // HMAC anahtarı Secrets.json'da (VerificationCodes:HmacKey). Yoksa ya da kısaysa uygulama AÇILIŞTA durur.
        string hmacKey = ReadVerificationKey(configuration[$"{VerificationCodeOptions.SectionName}:{nameof(VerificationCodeOptions.HmacKey)}"]);
        services.Configure<VerificationCodeOptions>(options => options.HmacKey = hmacKey);

        services.AddSingleton<VerificationCodeHasher>();   // Anahtar bir kez okunur, durum tutmaz
        services.AddScoped<VerificationCodeService>();     // Kod gönderme, sınırlar, doğrulama (P4-P7 handler'ları kullanır)

        services.AddScoped<PasswordResetAccountFinder>();  // Şifremi unuttum: kod gönderilebilecek hesabı bulur (P4)
        services.AddScoped<SessionTerminator>();           // Oturumları kapatma: refresh token iptali, damga önbelleği, SessionsChanged (P5)

        services.AddScoped<SuspiciousActivityLinks>();     // "Bu işlemi ben yapmadım" bağlantısının bileti: verme, okuma, iptal (P8)
        services.AddScoped<AccountSecuredNotifier>();      // Hesap güvenliğe alındı: İK'lara ve müdüre e-posta ve sinyal (P8)

        services.AddScoped<CurrentPasswordChecker>();      // Profilim'de mevcut şifre: hatalı deneme sayacı ve kilit (P5, P6, P7)
        services.AddScoped<EmailChangeGuard>();            // E-postayı değiştir: 24 saat kuralı ve yeni adresin uygunluğu (P6)


        services.AddScoped<PhoneChangeGuard>();            // Telefonu değiştir: 24 saat kuralı ve yeni numaranın uygunluğu (P7)


        services.AddScoped<CompanySuspensionService>();    // Şirketi askıya alma ve askıdan çıkarma: uygulama sahibi ve gece işi (O2)

        services.AddScoped<SecurityAttentionBuilder>();    // Güvenlik sayfasının "Dikkat" kartları (Y2)
        services.AddSingleton<SecurityAlertThrottle>();   // Saldırı uyarılarının saatlik sınırı, ortak bellekte (Y2)
        services.AddScoped<SecurityAlertNotifier>();       // Saldırı olunca uygulama sahibine e-posta (Y2)

        services.AddScoped<SupportAttachmentService>();    // Destek dosyaları: yükleme adresi, kontrol, taşıma (D1)
        services.AddScoped<SupportTicketWriter>();         // Talebe mesaj ve iç not ekleyen tek yer (D1)
        services.AddScoped<SupportTicketResultBuilder>();  // Talebin müşteri ve uygulama sahibi görünümü (D1)

        services.AddScoped<SupportNotificationService>();  // Kime hangi e-posta, kime canlı sinyal (D2)
        services.AddScoped<SupportAnswerEmailJob>();       // Giriş yapamayana cevabın e-postası (D2)
        services.AddScoped<SupportTicketJob>();            // Her gece 01:30: çözme, kapatma, silme (D2)


        // Yapay zekâ
        services.AddScoped<AiClient>();                    // Özelliklerin yapay zekâya ulaştığı tek yer: yedek model, masraf, uyarı
        services.AddScoped<AiConfiguration>();             // Kullanılan anahtar ve modeller
        services.AddScoped<AiUsageWriter>();               // Her isteğin masraf satırı
        services.AddSingleton<AiStatusMonitor>();         // O anki durum ve e-posta sınırı, ortak bellekte
        services.AddScoped<AiOwnerNotifier>();             // Sorun olunca uygulama sahibine e-posta
        services.AddScoped<AiModelTester>();               // Panelden yapılan denemeler
        services.AddScoped<AiModelSwitcher>();             // Model değiştirme ve önceki modele dönme
        services.AddSingleton<PendingAiKeys>();            // SMS kodu beklenen yeni anahtar, ortak bellekte ve şifreli
        services.AddScoped<AiKeyCodeSender>();             // Anahtar onay kodu

        services.AddScoped<CompanyAiAccess>();             // Bu şirkette yapay zekâ çalışır mı? Kuralın tek yeri
        services.AddScoped<AiLimitAlerter>();              // Harcama uyarıları: %80, %100, birden artış, toplam sınır
        services.AddScoped<AiSpikeCalculator>();           // "Bugün normalinin 3 katı" hesabı
        services.AddScoped<AiCostReportBuilder>();         // Masraf sayfası ve Excel'in verisi
        services.AddScoped<CompanyAiAdmin>();              // Uygulama sahibi: aç, durdur, sınır, ek hak
        services.AddScoped<AiLimitEditor>();               // Paket sınırları ve "Hepsini durdur"
        services.AddScoped<CompanyAiConsentService>();     // Müdürün kararı


        // Atria Asistan
        services.AddScoped<AssistantMessageCodec>();       // İçeriğin şifrelenmesi ve ekrana çevrilmesi
        services.AddScoped<AssistantMessenger>();          // Diğer modüllerin Asistan'dan mesaj gönderdiği yer
        services.AddScoped<TaskApprovalMessenger>();       // Onay bekleyen görevler, kişi başına tek mesajda
        services.AddScoped<AssistantAnswerBuilder>();      // Hazır düğmelerin cevapları
        services.AddScoped<AssistantTextAnswerer>();       // Yazarak sorulan sorular
        services.AddScoped<AssistantWriter>();             // Yazı yardımı: düzeltme, çeviri, özetleme, taslak
        services.AddScoped<AssistantQuota>();              // Kişinin günlük soru hakkı
        services.AddScoped<AssistantRecentTalk>();         // Peş peşe soru: son yarım saatin soru ve cevapları
        services.AddScoped<MorningSummaryBuilder>();       // Bir şirketin sabah özetleri
        services.AddScoped<MorningSummaryJob>();           // 5 dakikada bir: mesaisi başlayan şirketlere sabah özeti
        services.AddScoped<AssistantCleanupJob>();         // Her gece 02:00: 90 günü geçen mesajları ve eski sayaçları sil



        // Toplantıda not alma
        services.AddScoped<MeetingNotesControl>();         // Not almanın başladığı, sürdüğü ve durduğu tek yer
        services.AddScoped<MeetingNoteConsents>();         // Kişilerin kendi sesi için cevapları
        services.AddScoped<MeetingNotesStateBuilder>();    // Ekranın verisi, bakan kişiye göre
        services.AddScoped<MeetingNotesContinueJob>();     // 2 saat sonra "devam etsin mi?", 5 dakika sonra durdur
        services.AddScoped<MeetingNotesAiClosedJob>();     // Yapay zekâ kapandı: süren not almaları durdur

        services.AddScoped<MeetingAudioGate>();            // Bu kişinin bu sesi yapay zekâya gidebilir mi? Her parçada sorulur
        services.AddScoped<SpeechTranscriber>();           // Sesi yazıya çevirir, emin olunmayanı bir kez daha dener
        services.AddScoped<MeetingNotesCleanupJob>();      // Her gece 2 yılı geçen onaylar, her saat özeti çıkmayan konuşmalar


        // Toplantı özeti
        services.AddScoped<MeetingSummarizer>();           // Konuşmadan özet: çıkar, dayanağını kontrol et, yaz
        services.AddScoped<MeetingSummaryWriter>();        // Özeti kaydeder, katılanlara gönderir, konuşmayı siler
        services.AddScoped<MeetingSummaryReader>();        // Tutanak ve PDF için
        services.AddScoped<MeetingSummaryCodec>();         // İçeriğin şifrelenmesi
        services.AddScoped<MeetingSummaryMessenger>();     // Özetin Asistan mesajları: kime gider, düzeltilince nasıl değişir
        services.AddScoped<MeetingSummaryOwnerGuard>();    // Düzeltme, paylaşma, yeniden deneme: sadece toplantı yöneticisi
        services.AddScoped<MeetingSummaryJob>();           // Toplantı bitince çalışır




        // Toplantı hafızası
        services.AddScoped<MeetingMemoryWriter>();         // Özeti aranabilir hâle getirir
        services.AddScoped<RememberedMeetingLoader>();     // Özetleri yetkiyi kontrol ederek açar
        services.AddScoped<MeetingMemorySearch>();         // Soruya en yakın, kişinin görebildiği toplantılar
        services.AddScoped<MeetingAsker>();                // Bulunan toplantılarla yapay zekâya sorar
        services.AddScoped<MeetingQuestionAnswerer>();     // Kaynaklı cevap: dayanağı olmayan cümle atılır
        services.AddScoped<MeetingListAnswerer>();         // Dönemin kararları, açık konular, son toplantı: kodla hazırlanır
        services.AddScoped<MeetingTextWriter>();           // Toplantıdan e-posta, mesaj, duyuru
        services.AddScoped<MeetingPreparer>();             // Toplantıya hazırlık ve gündem taslağı
        services.AddScoped<MeetingMemoryJob>();            // Özet hazır olunca ve saatte bir





        return services;
    }


    // Base64 olmalı ve en az 32 bayt: kısa anahtarla HMAC özeti tahmin edilebilir hale gelir
    private static string ReadVerificationKey(string? base64Key)
    {
        byte[] buffer = new byte[256];
        if (string.IsNullOrWhiteSpace(base64Key) ||
            !Convert.TryFromBase64String(base64Key, buffer, out int length) ||
            length < VerificationCodeOptions.MinimumKeyBytes)
        {
            throw new InvalidOperationException(
                $"Secrets.json'da 'VerificationCodes:HmacKey' bulunamadı ya da {VerificationCodeOptions.MinimumKeyBytes} bayttan kısa (Base64 olmalı).");
        }

        return base64Key;
    }
}