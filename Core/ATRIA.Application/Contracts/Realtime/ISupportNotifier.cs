namespace ATRIA.Application.Contracts.Realtime;

// Destek taleplerinin canlı yayın yolu (uygulaması API'de: SupportNotifier).
// Sinyalde sadece talebin Id'si var; ekran güncel hâli API'den ister, yetki kontrolü orada yapılır.
public interface ISupportNotifier
{
    // Şirket tarafı: talebi açan ve müdürler
    Task CompanyTicketChangedAsync(IReadOnlyCollection<Guid> userIds, Guid ticketId);

    // Uygulama sahibi
    Task OwnerTicketChangedAsync(Guid ticketId);
}