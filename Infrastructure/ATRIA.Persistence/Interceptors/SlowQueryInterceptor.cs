using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Data.Common;

namespace ATRIA.Persistence.Interceptors;

// Yavaş sorguyu loga uyarı olarak yazar (konsol, günlük dosya ve Seq). Hiçbir handler bunu bilmez: EF Core her sorgudan
// sonra buraya uğrar. İstekten gelen sorguda istek kodu da görünür (RequestLogEnricher); gece işlerinde istek kodu olmaz.
//
// KVKK: sorgudaki DEĞERLER yazılmaz. SQL metninde değerin yerinde @p0 gibi bir ad durur; parametrelere burada hiç bakılmaz.
//
// Süre: sorgunun gönderilmesinden ilk cevabın gelmesine kadar. Çok satırın okunması bu süreye girmez,
// onu "Yavaş istek" kaydı gösterir (LoggingBehavior).
// Hangfire kendi kuyruk sorgularını EF Core'suz çalıştırır, onlar buraya gelmez.
// Kararlar: proje notları, "Redis adımı, 1. adım kararları (26 Aralık 2026)".
public class SlowQueryInterceptor(ILogger<SlowQueryInterceptor> logger) : DbCommandInterceptor
{
    private static readonly TimeSpan Threshold = TimeSpan.FromMilliseconds(500);
    private const int MaxSqlLength = 4000;   // Çok uzun sorgu kaydı şişirmesin

    // Sadece async sürümler eziliyor: projede veritabanına senkron gidilmez (AuditInterceptor'daki gibi)

    // Liste ve tek kayıt okuyan sorgular, SaveChanges'in yazdıkları
    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        WriteIfSlow(command, eventData.Duration, "tamamlandı");
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    // Sonuç döndürmeyenler: toplu güncelleme ve silme (ExecuteUpdate, ExecuteDelete)
    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        WriteIfSlow(command, eventData.Duration, "tamamlandı");
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    // Tek değer döndürenler
    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        WriteIfSlow(command, eventData.Duration, "tamamlandı");
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    // Hata verenler. En yavaş sorgular burada: 30 saniyede bitmeyen sorgu zaman aşımıyla hata verir.
    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        WriteIfSlow(command, eventData.Duration, "hata verdi");
        return base.CommandFailedAsync(command, eventData, cancellationToken);
    }

    // Kişi beklemeyip sayfadan ayrıldı, sorgu yarıda kesildi
    public override Task CommandCanceledAsync(
        DbCommand command,
        CommandEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        WriteIfSlow(command, eventData.Duration, "yarıda kesildi");
        return base.CommandCanceledAsync(command, eventData, cancellationToken);
    }

    private void WriteIfSlow(DbCommand command, TimeSpan duration, string outcome)
    {
        if (duration < Threshold)
        {
            return;
        }

        string sql = command.CommandText;
        if (sql.Length > MaxSqlLength)
        {
            sql = sql[..MaxSqlLength] + "...";
        }

        logger.LogWarning("Yavaş sorgu: {ElapsedMs} ms, {Outcome}. {Sql}", (long)duration.TotalMilliseconds, outcome, sql);
    }
}