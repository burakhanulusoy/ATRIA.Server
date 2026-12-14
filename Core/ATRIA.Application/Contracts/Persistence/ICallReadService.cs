namespace ATRIA.Application.Contracts.Persistence;

// Aramaların şirket filtresi KAPALI okumaları (webhook ve arka plan işleri token'sız çalışır; şirket elle verilir).
// Neden repository değil? Repository her zaman giriş yapanın şirketiyle filtreler (IMeetingReadService ile aynı sebep).
public interface ICallReadService
{
    // Aramanın şirketi. Sadece imzası doğrulanmış LiveKit webhook'u işlenirken kullanılır.
    Task<Guid?> GetCallCompanyIdAsync(Guid callId, CancellationToken cancellationToken = default);

    // Şu an SÜREN (açılmış) bir görüşmede olanlar ("Görüşmede" durumu). Çalan arama sayılmaz. userIds null ise şirketin tamamı.
    Task<IReadOnlySet<Guid>> GetUsersInCallAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default);
}