using ATRIA.Application.Contracts.Persistence;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

public class MeetingMessageStore(AppDbContext context) : IMeetingMessageStore
{
    public async Task DeleteAllAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        // ExecuteDeleteAsync: doğrudan DELETE sorgusu. SaveChanges'ten geçmediği için soft delete
        // interceptor'ı devreye girmez; satırlar gerçekten silinir. Şirket filtresi çalışır.
        // Soft delete filtresi kapatılır: önceden (olmaz ama) işaretlenmiş satır kalırsa o da gitsin.
        await context.MeetingMessages
            .IgnoreQueryFilters([QueryFilterNames.SoftDelete])
            .Where(m => m.MeetingId == meetingId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}