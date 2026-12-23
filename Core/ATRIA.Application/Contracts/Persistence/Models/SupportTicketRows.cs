using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Hangi talepler görünür? Her sorgu bunu ister, "hepsi" yanlışlıkla seçilemesin.
//   ForOwner: bütün şirketler (uygulama sahibi)
//   ForManager: giriş yapanın şirketindeki bütün talepler (şirket filtresi AppDbContext'te)
//   ForOpener: şirketinde sadece kendi açtıkları (İK)
public sealed record SupportScope
{
    public bool AllCompanies { get; private init; }
    public Guid? OpenedById { get; private init; }

    public static readonly SupportScope ForOwner = new() { AllCompanies = true };
    public static readonly SupportScope ForManager = new();

    public static SupportScope ForOpener(Guid userId)
    {
        return new SupportScope { OpenedById = userId };
    }
}

// Statuses boşsa hepsi. Number: arama bir talep numarasıysa ("D-2026-000148" ya da "148").
public record SupportTicketFilter(IReadOnlyCollection<SupportTicketStatus> Statuses, string? Search, long? Number);

public record SupportTicketRow(
    Guid Id,
    long Number,
    DateTime CreatedAt,
    string Title,
    SupportTopic Topic,
    SupportPriority Priority,
    SupportTicketStatus Status,
    Guid? OpenedById,
    string OpenedByName,
    string? OpenedByRole,
    Guid? CompanyId,
    string? CompanyName,
    DateTime LastActivityAt,
    DateTime? WaitingSince,
    DateTime? ResolvedAt,
    bool HasUnreadReply);

// Ortalama ilk cevap ve "bu ay açılan" için
public record SupportTimingRow(DateTime CreatedAt, DateTime? FirstRepliedAt, SupportTicketStatus Status);


// Saklama süresi dolan talep. CompanyId: giriş yapamayanın talebinde boş (şirketin işlem kaydına yazılmaz).
public record SupportExpiredRow(Guid Id, Guid? CompanyId);












