using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekânın o anki durumu: son çalışan istek, süren sorunlar, hangi iş yedek modelde.
// Singleton, bellekte: uygulama yeniden başlarsa ilk istekte ya da 5 dakikalık kontrolde yeniden öğrenir.
public class AiStatusMonitor
{
    // Ana model bozulunca bu süre boyunca doğrudan yedeğe gidilir, sonra ana model tekrar denenir
    private static readonly TimeSpan MainRetryDelay = TimeSpan.FromMinutes(5);

    // Aynı sorun için uygulama sahibine en fazla 6 saatte bir e-posta
    private static readonly TimeSpan EmailGap = TimeSpan.FromHours(6);

    private readonly object gate = new();
    private readonly Dictionary<AiJob, JobState> jobs = [];
    private readonly Dictionary<string, DateTime> emailedAt = [];
    private AiProblem? connectionProblem;
    private DateTime? lastSuccessAt;

    public void RecordMainWorked(AiJob job, DateTime now)
    {
        lock (gate)
        {
            jobs.Remove(job);
            connectionProblem = null;
            lastSuccessAt = now;
        }
    }

    // mainFailed: ana model bu istekte denendi ve cevap vermedi (false: hiç denenmedi, bekleme süresi uzamaz)
    public void RecordFallbackWorked(AiJob job, bool mainFailed, DateTime now)
    {
        lock (gate)
        {
            JobState state = GetState(job);
            state.FallbackSince ??= now;
            state.Problem = null;
            if (mainFailed)
            {
                state.RetryMainAt = now + MainRetryDelay;
            }

            connectionProblem = null;
            lastSuccessAt = now;
        }
    }

    public void RecordFailure(AiJob job, AiFailureKind kind, DateTime now)
    {
        lock (gate)
        {
            if (IsConnectionProblem(kind))
            {
                connectionProblem = Continue(connectionProblem, kind, now);
                return;
            }

            JobState state = GetState(job);
            state.Problem = Continue(state.Problem, kind, now);
            state.FallbackSince = null;
            state.RetryMainAt = null;
        }
    }

    // Sistem durumunun ücretsiz kontrolü. Bakiyeyi göstermez: bakiye sorunu gerçek bir istek çalışınca kapanır.
    public void RecordCheck(AiFailureKind? failure, DateTime now)
    {
        lock (gate)
        {
            if (failure is AiFailureKind kind)
            {
                connectionProblem = Continue(connectionProblem, kind, now);
                return;
            }

            if (connectionProblem?.Kind != AiFailureKind.NoBalance)
            {
                connectionProblem = null;
                lastSuccessAt = now;
            }
        }
    }

    public bool ShouldSkipMain(AiJob job, DateTime now)
    {
        lock (gate)
        {
            return jobs.TryGetValue(job, out JobState? state) && state.RetryMainAt > now;
        }
    }

    // Model değişti: o işin eski sorunu geçersiz
    public void ResetJob(AiJob job)
    {
        lock (gate)
        {
            jobs.Remove(job);
        }
    }

    // Anahtar değişti: eski sorunların hepsi geçersiz
    public void ResetAll(DateTime now)
    {
        lock (gate)
        {
            jobs.Clear();
            emailedAt.Clear();
            connectionProblem = null;
            lastSuccessAt = now;
        }
    }

    public bool TryTakeEmail(string key, DateTime now)
    {
        lock (gate)
        {
            if (emailedAt.TryGetValue(key, out DateTime sentAt) && now - sentAt < EmailGap)
            {
                return false;
            }

            emailedAt[key] = now;
            return true;
        }
    }

    public AiStatusSnapshot GetSnapshot()
    {
        lock (gate)
        {
            List<AiJobStatus> statuses = jobs
                .OrderBy(j => j.Key)
                .Select(j => new AiJobStatus(j.Key, j.Value.FallbackSince, j.Value.Problem))
                .ToList();

            return new AiStatusSnapshot(lastSuccessAt, connectionProblem, statuses);
        }
    }

    // Bütün işleri etkileyen sorunlar; diğerleri tek bir modelin sorunudur
    public static bool IsConnectionProblem(AiFailureKind kind)
    {
        return kind is AiFailureKind.InvalidKey or AiFailureKind.NoBalance or AiFailureKind.Unavailable;
    }

    // Aynı sorun sürüyorsa başlangıcı değişmez
    private static AiProblem Continue(AiProblem? current, AiFailureKind kind, DateTime now)
    {
        return current is not null && current.Kind == kind ? current : new AiProblem(kind, now);
    }

    private JobState GetState(AiJob job)
    {
        if (!jobs.TryGetValue(job, out JobState? state))
        {
            state = new JobState();
            jobs[job] = state;
        }

        return state;
    }

    private sealed class JobState
    {
        public DateTime? FallbackSince { get; set; }
        public DateTime? RetryMainAt { get; set; }
        public AiProblem? Problem { get; set; }
    }
}