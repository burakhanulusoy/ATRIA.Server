using ATRIA.Application.Features.Assistant.Jobs;
using ATRIA.Application.Features.Companies.Jobs;
using ATRIA.Application.Features.Leaves.Jobs;
using ATRIA.Application.Features.MeetingMemories.Jobs;
using ATRIA.Application.Features.MeetingNotes.Jobs;
using ATRIA.Application.Features.Meetings.Jobs;
using ATRIA.Application.Features.MessageRetention.Jobs;
using ATRIA.Application.Features.Notifications.Jobs;
using ATRIA.Application.Features.Office.Jobs;
using ATRIA.Application.Features.Reports.Jobs;
using ATRIA.Application.Features.Support.Jobs;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Infrastructure.Extensions;

// Zamanlanmış (tekrarlayan) Hangfire işlerinin TEK listesi. Program.cs'ten uygulama açılırken bir kez çağrılır.
//
// AddOrUpdate: iş yoksa ekler, varsa saatini günceller. Her açılışta çağırmak güvenli, iş çoğalmaz.
// Saatler cron biçiminde: "dakika saat gün ay haftanın-günü". Saat dilimi Türkiye.
// Sunucu o saatte kapalıysa Hangfire kaçırılan işi açılışta BİR KEZ çalıştırır.
// Panel (sadece geliştirmede): /hangfire > Recurring Jobs. "Trigger now" ile beklemeden çalıştırılabilir.
public static class RecurringJobRegistration
{
    private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static void RegisterRecurringJobs(this IServiceProvider services)
    {
        IRecurringJobManager jobs = services.GetRequiredService<IRecurringJobManager>();
        var options = new RecurringJobOptions { TimeZone = Turkey };

        // Her gece 00:00: izni başlayanların ve bitenlerin durumunu ofise yayınla
        jobs.AddOrUpdate<LeavePresenceJob>(
            "leave-presence-midnight",
            job => job.RunAsync(CancellationToken.None),
            "0 0 * * *",
            options);

        // Her yıl 1 Aralık 03:00: ertesi yılın sabit resmî tatillerini ekle
        jobs.AddOrUpdate<PublicHolidayJob>(
            "public-holidays-yearly",
            job => job.RunAsync(CancellationToken.None),
            "0 3 1 12 *",
            options);

        // Her gece 00:30: dünün aktiflik özetini çıkar, saklama süresi dolan kayıtları sil (raporlar)
        jobs.AddOrUpdate<ActivitySummaryJob>(
            "activity-summary-nightly",
            job => job.RunAsync(CancellationToken.None),
            "30 0 * * *",
            options);

        // Her gece 01:00: abonelik uyarı e-postaları (7 ve 1 gün kala), ek süresi biten şirketi askıya alma (O2)
        jobs.AddOrUpdate<CompanySubscriptionJob>(
            "company-subscription-nightly",
            job => job.RunAsync(CancellationToken.None),
            "0 1 * * *",
            options);


        // Her gece 01:30: 7 gün yazılmayan destek talebini çöz, çözülenleri kapat, 2 yıllıkları sil (D2)
        jobs.AddOrUpdate<SupportTicketJob>(
            "support-tickets-nightly",
            job => job.RunAsync(CancellationToken.None),
            "30 1 * * *",
            options);

        // Her gece 02:00: 90 günü geçen Atria Asistan mesajlarını sil
        jobs.AddOrUpdate<AssistantCleanupJob>(
            "assistant-messages-nightly",
            job => job.RunAsync(CancellationToken.None),
            "0 2 * * *",
            options);



        // Her gece 02:15: 90 günü geçen bildirimleri sil
        jobs.AddOrUpdate<NotificationCleanupJob>(
            "notifications-nightly",
            job => job.RunAsync(CancellationToken.None),
            "15 2 * * *",
            options);


        // Her gece 02:30: 2 yılı geçen not alma onaylarını ve kalan "İstemiyorum" cevaplarını sil
        jobs.AddOrUpdate<MeetingNotesCleanupJob>(
            "meeting-notes-nightly",
            job => job.RunAsync(CancellationToken.None),
            "30 2 * * *",
            options);

        // Her gece 03:00: saklama süresi dolan mesajları ve dosyalarını sil
        jobs.AddOrUpdate<MessageRetentionJob>(
            "message-retention-nightly",
            job => job.RunAsync(CancellationToken.None),
            "0 3 * * *",
            options);

        // Saatte bir: özeti çıkmamış toplantı konuşmalarını 24 saat dolmadan sil
        jobs.AddOrUpdate<MeetingNotesCleanupJob>(
            "meeting-speech-hourly",
            job => job.DeleteSpeechAsync(CancellationToken.None),
            "15 * * * *",
            options);

        // Saatte bir: Asistan'ın henüz arayamadığı ya da eskiyen toplantı özetlerini hazırla
        jobs.AddOrUpdate<MeetingMemoryJob>(
            "meeting-memory-hourly",
            job => job.RefreshAsync(CancellationToken.None),
            "45 * * * *",
            options);

        // 5 dakikada bir: mesaisi başlayan şirketlerin sabah özetini gönder (şirket başına günde bir kez)
        jobs.AddOrUpdate<MorningSummaryJob>(
            "morning-summary",
            job => job.RunAsync(CancellationToken.None),
            "*/5 * * * *",
            options);

        // 10 dakikada bir: süren toplantıları LiveKit'le eşitle (kaçan webhook'lar, hayalet toplantılar)
        jobs.AddOrUpdate<MeetingReconcileJob>(
            "meeting-reconcile",
            job => job.RunAsync(CancellationToken.None),
            "*/10 * * * *",
            options);

    }
}