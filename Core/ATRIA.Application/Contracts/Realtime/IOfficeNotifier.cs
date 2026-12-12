using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Realtime;

// Handler'ların canlı yayın yapma yolu. Application SignalR'ı TANIMAZ; bu arayüzü bilir.
// Uygulaması API katmanında (OfficeNotifier, IHubContext ile). Bağımlılık yönü: API -> Application.
public interface IOfficeNotifier
{
    Task LayoutChangedAsync(Guid companyId, Guid departmentId);
    Task PresenceChangedAsync(Guid companyId, Guid userId, PresenceStatus status);
}