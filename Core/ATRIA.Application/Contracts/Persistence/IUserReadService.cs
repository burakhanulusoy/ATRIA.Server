using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Kullanıcılar üzerinde OKUMA sorguları.
// Neden ayrı bir servis? AppUser, BaseEntity'den türemiyor (IdentityUser'dan türüyor); generic repository kullanılamıyor.
// Application EF Core'u tanımadığı için sayım, sayfalama ve projeksiyon burada değil Persistence'ta yazılır.
// DİKKAT: AppUser'da şirket filtresi YOK. Buradaki HER sorgu şirketi açıkça parametre olarak alır.
public interface IUserReadService
{
    // Şirkette koltuk tutan kişi sayısı (aktif + ilk girişi bekleyen). Paket sınırı (UserLimit) kontrolü için.
    Task<int> CountSeatHoldersAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Kişiler listesinin bir sayfası + filtreye uyan toplam kişi sayısı
    Task<(IReadOnlyList<PersonListRow> Rows, int TotalCount)> GetPeoplePageAsync(
        Guid companyId, PeopleListFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // "Taslaklar" düğmesindeki rozet
    Task<int> CountDraftsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // Excel'e aktarma: filtreye uyan HERKES (sayfasız)
    Task<IReadOnlyList<PersonExportRow>> GetPeopleForExportAsync(
        Guid companyId, PeopleListFilter filter, CancellationToken cancellationToken = default);

    // Departman kanalının canlı mesaj alıcıları: departmandaki açık hesaplar + şirketin müdürü ve İK'sı
    Task<IReadOnlyList<Guid>> GetDepartmentChannelAudienceAsync(Guid companyId, Guid departmentId, CancellationToken cancellationToken = default);

    // Verilen kişilerin kısa kartları (şirket içinde)
    Task<IReadOnlyList<UserCardRow>> GetUserCardsAsync(Guid companyId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);


    // Sohbet üyeleri. userIds verilirse sadece o kişiler (özel sohbet, kapalı hesap dahil);
    // verilmezse şirketin (departmanId varsa o departmanın) AKTİF çalışanları.
    Task<IReadOnlyList<ConversationMemberRow>> GetConversationMembersAsync(Guid companyId, Guid? departmentId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default);

    // Şirkette verilen roldeki AKTİF kişiler (ad ve e-posta). İzin onaylayıcılarını ve bildirim alıcılarını bulmak için.
    // Örnek: GetActiveUsersInRoleAsync(companyId, RoleNames.HumanResources) → şirketin aktif İK çalışanları
    Task<IReadOnlyList<UserContactRow>> GetActiveUsersInRoleAsync(Guid companyId, string roleName, CancellationToken cancellationToken = default);

    // Uygulama sahibinin hesabı (şirketi yok). Zilindeki bildirimlerin alıcısını bulmak için.
    Task<IReadOnlyList<Guid>> GetAppOwnerIdsAsync(CancellationToken cancellationToken = default);


    // Cep telefonu şirkette başka bir hesapta kayıtlı mı? Taslaklar sayılır, kapatılmış hesaplar sayılmaz.
    // exceptUserId: güncellenen kişinin kendisi (kendi numarası "başkasında" sayılmasın).
    Task<bool> IsPhoneNumberTakenAsync(Guid companyId, string phoneNumber, Guid? exceptUserId, CancellationToken cancellationToken = default);

    // Kişinin güncel güvenlik damgası (oturum kontrolü, SessionStampValidator). Kişi yoksa null.
    Task<string?> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken = default);

    // Kişilerin Atria'ya eklendiği an (UTC). İzin bakiyesinin devir zinciri bu yıldan başlar (toplu bakiye, izin defteri).
    Task<IReadOnlyDictionary<Guid, DateTime>> GetCreatedAtAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

}