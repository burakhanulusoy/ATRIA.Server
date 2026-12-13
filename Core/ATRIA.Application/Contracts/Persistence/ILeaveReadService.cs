using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// İzin listelerinin ve takvimin OKUMA sorguları (sayfalama, tarih aralığı, kişi bilgisiyle birleştirme).
// Neden repository değil? Sayfalama ve projeksiyon EF Core işi; Application EF'i tanımaz (IUserReadService ile aynı sebep).
// LeaveRequest CompanyEntity olduğu için şirket filtresi otomatik.
public interface ILeaveReadService
{
    // Bir kişinin talepleri, sayfa sayfa, en yeni başlangıç tarihi üstte. "Tüm taleplerim" tablosu.
    Task<(IReadOnlyList<LeaveRow> Rows, int TotalCount)> GetUserLeavesPageAsync(
        Guid userId, LeaveListFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // Verilen durumlardaki talepler. from/to verilirse sadece bu aralıkla KESİŞENLER; departmentId verilirse o departman.
    // Onay bekleyenler listesi ve takvimler kullanır.
    Task<IReadOnlyList<LeaveRow>> GetLeavesAsync(
        IReadOnlyCollection<LeaveStatus> statuses, DateOnly? from, DateOnly? to, Guid? departmentId, CancellationToken cancellationToken = default);

    // Takvimin satırları: şirketin (departmentId varsa o departmanın) hesabı açık kişileri, departman ve ada göre sıralı
    Task<IReadOnlyList<CalendarPersonRow>> GetCalendarPeopleAsync(
        Guid companyId, Guid? departmentId, CancellationToken cancellationToken = default);

    // Verilen günde ONAYLI ve TAM GÜN izinde olanların Id'leri. userIds verilirse sadece onların arasından.
    // Yarım gün izin sayılmaz: kişi günün diğer yarısında çalışıyor. Ofisteki "İzinli" durumu bunu kullanır.
    // Şirket ELLE verilir (filtre yerine): hub ve arka plan işleri de token'a bakmadan güvenle kullanabilsin.
    Task<IReadOnlySet<Guid>> GetUsersOnLeaveAsync(
        Guid companyId, DateOnly date, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default);

}