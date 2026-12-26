using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;
using System.Text.Json;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekânın o anki durumu: son çalışan istek, süren sorunlar, hangi iş yedek modelde. Bütün API'lerde ortak (ISharedStore):
// bir API'nin fark ettiği sorunu diğeri de bilir, ekran hangi API'den açılırsa açılsın aynıdır, aynı sorunun e-postası bir kez gider.
// Kaybolursa (Redis yeniden başlarsa) ilk istekte ya da 5 dakikalık kontrolde yeniden öğrenilir.
//
// Her bilgi AYRI kayıtta durur (son başarı, bağlantı sorunu, her işin durumu): iki API aynı anda farklı işleri yazarsa
// birbirinin yazdığını ezmez.
public class AiStatusMonitor(ISharedStore store)
{
    // Ana model bozulunca bu süre boyunca doğrudan yedeğe gidilir, sonra ana model tekrar denenir
    private static readonly TimeSpan MainRetryDelay = TimeSpan.FromMinutes(5);

    // Aynı sorun için uygulama sahibine en fazla 6 saatte bir haber
    private static readonly TimeSpan AlertGap = TimeSpan.FromHours(6);

    // Hiç istek gelmezse durum bu kadar saklanır
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private const string LastSuccessKey = "ai-status:last-success";
    private const string ConnectionProblemKey = "ai-status:connection-problem";

    private static readonly AiFailureKind[] ConnectionProblems = [AiFailureKind.InvalidKey, AiFailureKind.NoBalance, AiFailureKind.Unavailable];

    public async Task RecordMainWorkedAsync(AiJob job, DateTime now)
    {
        await store.RemoveAsync(JobKey(job));
        await RecordSuccessAsync(now);
    }

    // mainFailed: ana model bu istekte denendi ve cevap vermedi (false: hiç denenmedi, bekleme süresi uzamaz)
    public async Task RecordFallbackWorkedAsync(AiJob job, bool mainFailed, DateTime now)
    {
        JobState? current = await ReadAsync<JobState>(JobKey(job));

        await WriteAsync(JobKey(job), new JobState(
            FallbackSince: current?.FallbackSince ?? now,
            RetryMainAt: mainFailed ? now + MainRetryDelay : current?.RetryMainAt,
            Problem: null));
        await RecordSuccessAsync(now);
    }

    public async Task RecordFailureAsync(AiJob job, AiFailureKind kind, DateTime now)
    {
        if (IsConnectionProblem(kind))
        {
            await RecordConnectionProblemAsync(kind, now);
            return;
        }

        JobState? current = await ReadAsync<JobState>(JobKey(job));
        await WriteAsync(JobKey(job), new JobState(FallbackSince: null, RetryMainAt: null, Continue(current?.Problem, kind, now)));
    }

    // Sistem durumunun ücretsiz kontrolü. Bakiyeyi göstermez: bakiye sorunu gerçek bir istek çalışınca kapanır.
    public async Task RecordCheckAsync(AiFailureKind? failure, DateTime now)
    {
        if (failure is AiFailureKind kind)
        {
            await RecordConnectionProblemAsync(kind, now);
            return;
        }

        AiProblem? current = await ReadAsync<AiProblem>(ConnectionProblemKey);
        if (current?.Kind != AiFailureKind.NoBalance)
        {
            await RecordSuccessAsync(now);
        }
    }

    public async Task<bool> ShouldSkipMainAsync(AiJob job, DateTime now)
    {
        JobState? state = await ReadAsync<JobState>(JobKey(job));
        return state?.RetryMainAt > now;
    }

    // Model değişti: o işin eski sorunu geçersiz
    public async Task ResetJobAsync(AiJob job)
    {
        await store.RemoveAsync(JobKey(job));
    }

    // Anahtar değişti: eski sorunların hepsi geçersiz, yeni sorun çıkarsa hemen haber verilir
    public async Task ResetAllAsync(DateTime now)
    {
        foreach (AiJob job in Enum.GetValues<AiJob>())
        {
            await store.RemoveAsync(JobKey(job));
            await store.RemoveAsync(FallbackAlertKey(job));
            await store.RemoveAsync(JobAlertKey(job));
        }

        foreach (AiFailureKind kind in ConnectionProblems)
        {
            await store.RemoveAsync(ConnectionAlertKey(kind));
        }

        await RecordSuccessAsync(now);
    }

    // Yedek model devrede: haber verme sırası bizde mi?
    public async Task<bool> TryTakeFallbackAlertAsync(AiJob job)
    {
        return await store.TryTakeAsync(FallbackAlertKey(job), AlertGap);
    }

    // Çalışmıyor: haber verme sırası bizde mi? Bakiye ve bağlantı bütün işleri etkiler: iş başına ayrı haber gitmez.
    public async Task<bool> TryTakeFailureAlertAsync(AiJob job, AiFailureKind kind)
    {
        return await store.TryTakeAsync(IsConnectionProblem(kind) ? ConnectionAlertKey(kind) : JobAlertKey(job), AlertGap);
    }

    public async Task<AiStatusSnapshot> GetSnapshotAsync()
    {
        var jobs = new List<AiJobStatus>();
        foreach (AiJob job in Enum.GetValues<AiJob>())
        {
            if (await ReadAsync<JobState>(JobKey(job)) is JobState state)
            {
                jobs.Add(new AiJobStatus(job, state.FallbackSince, state.Problem));
            }
        }

        return new AiStatusSnapshot(
            await ReadAsync<DateTime?>(LastSuccessKey),
            await ReadAsync<AiProblem>(ConnectionProblemKey),
            jobs);
    }

    // Bütün işleri etkileyen sorunlar; diğerleri tek bir modelin sorunudur
    private static bool IsConnectionProblem(AiFailureKind kind)
    {
        return ConnectionProblems.Contains(kind);
    }

    private async Task RecordSuccessAsync(DateTime now)
    {
        await store.RemoveAsync(ConnectionProblemKey);
        await WriteAsync(LastSuccessKey, now);
    }

    private async Task RecordConnectionProblemAsync(AiFailureKind kind, DateTime now)
    {
        AiProblem? current = await ReadAsync<AiProblem>(ConnectionProblemKey);
        await WriteAsync(ConnectionProblemKey, Continue(current, kind, now));
    }

    // Aynı sorun sürüyorsa başlangıcı değişmez
    private static AiProblem Continue(AiProblem? current, AiFailureKind kind, DateTime now)
    {
        return current is not null && current.Kind == kind ? current : new AiProblem(kind, now);
    }

    private async Task<T?> ReadAsync<T>(string key)
    {
        string? json = await store.GetAsync(key);
        return json is null ? default : JsonSerializer.Deserialize<T>(json);
    }

    private async Task WriteAsync<T>(string key, T value)
    {
        await store.SetAsync(key, JsonSerializer.Serialize(value), Lifetime);
    }

    private static string JobKey(AiJob job)
    {
        return $"ai-status:job:{job}";
    }

    private static string FallbackAlertKey(AiJob job)
    {
        return $"ai-alert:fallback:{job}";
    }

    private static string JobAlertKey(AiJob job)
    {
        return $"ai-alert:job:{job}";
    }

    private static string ConnectionAlertKey(AiFailureKind kind)
    {
        return $"ai-alert:connection:{kind}";
    }

    private sealed record JobState(DateTime? FallbackSince, DateTime? RetryMainAt, AiProblem? Problem);
}