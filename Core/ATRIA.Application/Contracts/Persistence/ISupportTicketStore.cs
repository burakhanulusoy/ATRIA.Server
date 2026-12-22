using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Destek talepleri. Kaydetme IUnitOfWork ile. Kimin hangi talepleri göreceğini scope belirler.
public interface ISupportTicketStore
{
    void Add(SupportTicket ticket);
    void AddMessage(SupportMessage message);   // Dosyalarıyla birlikte

    // Değiştirmek için. Görmeye yetkisi yoksa da null: talebin var olduğu anlaşılmasın.
    Task<SupportTicket?> FindAsync(Guid id, SupportScope scope, CancellationToken cancellationToken = default);

    // Uygulama sahibinde cevap bekleyenler önce (acil, sonra en eski); şirkette son yazışılan önce
    Task<(List<SupportTicketRow> Rows, int TotalCount)> GetPageAsync(SupportScope scope, SupportTicketFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // Durum başına talep sayısı. Hiç olmayan durum sözlükte bulunmaz.
    Task<IReadOnlyDictionary<SupportTicketStatus, int>> GetStatusCountsAsync(SupportScope scope, CancellationToken cancellationToken = default);

    // Eskiden yeniye. includeNotes false ise iç notlar veritabanından HİÇ okunmaz.
    Task<List<SupportMessage>> GetMessagesAsync(Guid ticketId, SupportScope scope, bool includeNotes, CancellationToken cancellationToken = default);

    // ---------- Uygulama sahibinin kartları (bütün şirketler) ----------
    Task<int> CountUrgentWaitingAsync(CancellationToken cancellationToken = default);
    Task<DateTime?> GetOldestWaitingSinceAsync(CancellationToken cancellationToken = default);
    Task<List<SupportTimingRow>> GetTimingsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<int> CountByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
}