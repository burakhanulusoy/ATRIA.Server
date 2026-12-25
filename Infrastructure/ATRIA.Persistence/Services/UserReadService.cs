using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Services;

public class UserReadService(AppDbContext context) : IUserReadService
{
    public async Task<int> CountSeatHoldersAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        // Veritabanında COUNT(*) olarak çalışır; kullanıcılar belleğe yüklenmez.
        // CompanyId koşulu ELLE yazıldı (AppUser'da şirket filtresi yok).
        return await context.Users
            .Where(u => u.CompanyId == companyId &&
                        (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin))
            .CountAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<PersonListRow> Rows, int TotalCount)> GetPeoplePageAsync(
        Guid companyId, PeopleListFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<AppUser> query = ApplyPeopleFilter(companyId, filter);

        // Filtreye uyan toplam (sayfa düğmeleri için). Veritabanında COUNT(*) olarak çalışır.
        int totalCount = await query.CountAsync(cancellationToken);

        // Contains'in SQL'e çevrilebilmesi için dizi olarak alıyoruz: "Type IN (1,2,3,4,5,6)"
        DocumentType[] requiredTypes = DocumentTypeRules.RequiredTypes.ToArray();

        // Select (projection): sadece gereken sütunlar gelir, varlık takip edilmez.
        // Alt sorgular (rol, belge sayısı, sağlık raporu) tek SQL'in içinde çalışır; satır başına ayrı sorgu YOK.
        List<PersonListRow> rows = await query
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Skip((page - 1) * pageSize)    // Önceki sayfaları atla
            .Take(pageSize)                 // Bu sayfa kadar al
            .Select(u => new PersonListRow(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                u.Title,
                u.ProfilePhotoPath,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null,
                context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .FirstOrDefault(),
                u.Status,
                u.LastLoginAt,
                // Yüklenmiş zorunlu belge TÜRÜ sayısı. EmployeeDocuments'ta şirket ve soft delete filtreleri otomatik.
                context.EmployeeDocuments
                    .Where(d => d.UserId == u.Id && d.IsCurrent && requiredTypes.Contains(d.Type))
                    .Select(d => d.Type)
                    .Distinct()
                    .Count(),
                context.EmployeeDocuments
                    .Where(d => d.UserId == u.Id && d.IsCurrent && d.Type == DocumentType.HealthReport)
                                       .Select(d => d.ExpiresOn)
                    .FirstOrDefault(),
                u.SecuredAt))
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    // Tek SQL (EXISTS). Kural Users tablosundaki kısmi tekil indeksle aynı: kapatılmış hesaplar sayılmaz.
    public async Task<bool> IsPhoneNumberTakenAsync(Guid companyId, string phoneNumber, Guid? exceptUserId, CancellationToken cancellationToken = default)
    {
        return await context.Users.AnyAsync(u =>
            u.CompanyId == companyId                                // Şirket ELLE
            && u.PhoneNumber == phoneNumber
            && u.Status != AccountStatus.Closed
            && (exceptUserId == null || u.Id != exceptUserId),
            cancellationToken);
    }


    public async Task<int> CountDraftsAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.CompanyId == companyId && u.Status == AccountStatus.Draft)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PersonExportRow>> GetPeopleForExportAsync(
        Guid companyId, PeopleListFilter filter, CancellationToken cancellationToken = default)
    {
        DocumentType[] requiredTypes = DocumentTypeRules.RequiredTypes.ToArray();

        // Liste sorgusunun aynısı, sayfasız ve sözleşme/iletişim sütunlarıyla.
        // u.Profile: bire bir ilişki (EmployeeProfile); SQL'de LEFT JOIN olur.
        List<PersonExportRow> rows = await ApplyPeopleFilter(companyId, filter)
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new PersonExportRow(
                u.FirstName,
                u.LastName,
                u.Email,
                u.PhoneNumber,
                u.Title,
                u.Department != null ? u.Department.Name : null,
                context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .FirstOrDefault(),
                u.Status,
                u.Profile != null ? u.Profile.StartDate : null,
                u.Profile != null ? u.Profile.WorkType : null,
                u.Profile != null ? u.Profile.ContractType : null,
                u.Profile != null ? u.Profile.ContractEndDate : null,
                u.Profile != null ? u.Profile.AnnualLeaveDays : (int?)null,
                context.EmployeeDocuments
                    .Where(d => d.UserId == u.Id && d.IsCurrent && requiredTypes.Contains(d.Type))
                    .Select(d => d.Type)
                    .Distinct()
                    .Count(),
                context.EmployeeDocuments
                    .Where(d => d.UserId == u.Id && d.IsCurrent && d.Type == DocumentType.HealthReport)
                    .Select(d => d.ExpiresOn)
                    .FirstOrDefault(),
                u.LastLoginAt))
            .ToListAsync(cancellationToken);

        return rows;
    }

    // ORTAK FİLTRE: liste ve Excel aynı kuralları kullanır (ekranda ne görünüyorsa dosyaya o çıkar).
    // IQueryable döner: sorgu sadece KURULUR, veritabanına henüz gitmez.
    private IQueryable<AppUser> ApplyPeopleFilter(Guid companyId, PeopleListFilter filter)
    {
        IQueryable<AppUser> query = context.Users.Where(u => u.CompanyId == companyId);   // Şirket ELLE

        // --- Hesap durumu ---
        if (filter.Status is null)
        {
            query = query.Where(u => u.Status != AccountStatus.Draft);   // "Tümü": taslaklar hariç
        }
        else
        {
            query = query.Where(u => u.Status == filter.Status);
        }
        // --- Güvenliğe alınmış hesaplar (Profilim P8) ---
        if (filter.Secured == true)
        {
            query = query.Where(u => u.SecuredAt != null);
        }

        // --- Departman ---
        if (filter.DepartmentId is not null)
        {
            query = query.Where(u => u.DepartmentId == filter.DepartmentId);
        }

        // --- Rol --- (roller UserRoles + Roles tablolarında; "bu kişinin bu adda bir rolü var mı?" alt sorgusu)
        if (!string.IsNullOrEmpty(filter.Role))
        {
            query = query.Where(u => context.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                context.Roles.Any(r => r.Id == ur.RoleId && r.Name == filter.Role)));
        }

        // --- Arama --- ILIKE: PostgreSQL'in büyük/küçük harf duyarsız LIKE'ı
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Kullanıcı "%" ya da "_" yazarsa joker karakter gibi çalışmasın diye kaçış karakteriyle işaretliyoruz
            string escaped = filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            string pattern = $"%{escaped}%";

            query = query.Where(u =>
                EF.Functions.ILike(u.FirstName + " " + u.LastName, pattern, "\\") ||
                EF.Functions.ILike(u.Email!, pattern, "\\") ||
                EF.Functions.ILike(u.Title, pattern, "\\"));
        }

        return query;
    }


    public async Task<IReadOnlyList<Guid>> GetDepartmentChannelAudienceAsync(Guid companyId, Guid departmentId, CancellationToken cancellationToken = default)
    {
        string[] adminRoles = [RoleNames.Manager, RoleNames.HumanResources];

        List<Guid> userIds = await context.Users
            .Where(u => u.CompanyId == companyId                                   // Şirket ELLE
                        && (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
                        && (u.DepartmentId == departmentId
                            || context.UserRoles.Any(ur => ur.UserId == u.Id
                                && context.Roles.Any(r => r.Id == ur.RoleId && adminRoles.Contains(r.Name!)))))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return userIds;
    }
    public async Task<IReadOnlyList<UserCardRow>> GetUserCardsAsync(Guid companyId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        List<UserCardRow> cards = await context.Users
            .Where(u => u.CompanyId == companyId && userIds.Contains(u.Id))   // Şirket ELLE
            .Select(u => new UserCardRow(u.Id, u.FirstName, u.LastName, u.Title, u.ProfilePhotoPath, u.ChosenStatus, u.Status))
            .ToListAsync(cancellationToken);

        return cards;
    }


    public async Task<IReadOnlyDictionary<Guid, DateTime>> GetCreatedAtAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.CreatedAt })
            .ToDictionaryAsync(u => u.Id, u => u.CreatedAt, cancellationToken);
    }


    public async Task<string?> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var row = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => new { u.SecurityStamp })
            .FirstOrDefaultAsync(cancellationToken);

        // Kişi yoksa null; damgası boşsa (olmamalı) boş metin: hiçbir token'la eşleşmez
        return row is null ? null : row.SecurityStamp ?? string.Empty;
    }

    public async Task<IReadOnlyList<ConversationMemberRow>> GetConversationMembersAsync(Guid companyId, Guid? departmentId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default)
    {
        // AppUser'da şirket filtresi yok: CompanyId AÇIKÇA kontrol edilir
        IQueryable<AppUser> query = context.Users.Where(u => u.CompanyId == companyId);

        if (userIds is not null)
        {
            query = query.Where(u => userIds.Contains(u.Id));
        }
        else
        {
            query = query.Where(u => u.Status == AccountStatus.Active);

            if (departmentId.HasValue)
            {
                query = query.Where(u => u.DepartmentId == departmentId.Value);
            }
        }

        return await query
            .Select(u => new ConversationMemberRow(u.Id, u.FirstName, u.LastName, u.ProfilePhotoPath, u.ChosenStatus, u.Status))
            .ToListAsync(cancellationToken);
    }

    // Verilen roldeki aktif kişiler. Rol, kişiler listesindeki rol filtresiyle aynı alt sorguyla aranır.
    // Tek SQL: kullanıcılar belleğe yüklenmez, sadece Id, ad ve e-posta gelir.
    public async Task<IReadOnlyList<UserContactRow>> GetActiveUsersInRoleAsync(Guid companyId, string roleName, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.CompanyId == companyId                                   // Şirket ELLE
                        && u.Status == AccountStatus.Active                          // İlk girişini yapmamış kişi onay veremez
                        && context.UserRoles.Any(ur => ur.UserId == u.Id
                            && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == roleName)))
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new UserContactRow(u.Id, u.FirstName + " " + u.LastName, u.Email ?? string.Empty))
            .ToListAsync(cancellationToken);
    }


    public async Task<IReadOnlyList<Guid>> GetAppOwnerIdsAsync(CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.Status == AccountStatus.Active
                        && context.UserRoles.Any(ur => ur.UserId == u.Id
                            && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AppOwner)))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }





}