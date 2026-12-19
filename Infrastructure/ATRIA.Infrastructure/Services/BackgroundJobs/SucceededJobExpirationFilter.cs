using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// Biten (başarılı ya da silinen) Hangfire işleri 24 saat yerine 1 saat sonra silinir.
// Neden: e-posta işlerinin içinde isimler, adresler ve "Bu işlemi ben yapmadım" biletleri duruyor; ne kadar kısa, o kadar güvenli.
// Başarısız işler bu süreye girmez (bitmiş sayılmaz): neden gitmediği panelde görülür, panel korumalı.
// Kararlar: proje notları, "Temizlik adımı kararları (19 Aralık 2026)".
public class SucceededJobExpirationFilter : JobFilterAttribute, IApplyStateFilter
{
    public static readonly TimeSpan ExpirationTimeout = TimeSpan.FromHours(1);

    public void OnStateApplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
        // Hangfire bu süreyi sadece bitmiş durumlarda (Succeeded, Deleted) kullanır
        context.JobExpirationTimeout = ExpirationTimeout;
    }

    public void OnStateUnapplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
    }
}