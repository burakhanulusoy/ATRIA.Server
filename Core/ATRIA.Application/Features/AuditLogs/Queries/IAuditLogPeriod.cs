namespace ATRIA.Application.Features.AuditLogs.Queries;

// İşlem kaydı uçlarının ortak dönemi (liste, özet, güvenlik ve Excel aynı doğrulamayı kullanır)
public interface IAuditLogPeriod
{
    DateOnly? From { get; }               // Boşsa: bitişten 30 gün geriye
    DateOnly? To { get; }                 // Boşsa: bugün (Türkiye)
}