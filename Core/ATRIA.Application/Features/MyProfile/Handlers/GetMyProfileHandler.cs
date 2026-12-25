using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MyProfile.Queries;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Application.Features.People.Results;
using ATRIA.Application.Features.People.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Profilim sayfası: giriş yapan kişinin kendi bilgileri, tek cevapta.
// Kişisel ve iş bilgileri ile özlük dosyası sadece görüntülenir (İK yönetir); T.C. maskeli, adres ve acil durum telefonu yok.
// Kararlar: proje notları, "Profilim P9 kararları (19 Aralık 2026)".
public class GetMyProfileHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    EmployeeDocumentsReader documentsReader,
    IAuditLogStore auditLogStore,
    IImageStorage imageStorage) : IRequestHandler<GetMyProfileQuery, BaseResult<MyProfileResult>>
{
    // "İK bilgini değiştirdi" bandı bu kadar süre görünür, sonra kendiliğinden kalkar
    private static readonly TimeSpan HrChangeBannerWindow = TimeSpan.FromDays(7);

    private static readonly string[] ContactChangeEvents = [AuditEvents.PhoneChanged.Code, AuditEvents.EmailChanged.Code];

    public async Task<BaseResult<MyProfileResult>> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<MyProfileResult>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        DateTime now = DateTime.UtcNow;
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

        var header = new ProfileHeaderResult(
            user.Id,
            user.FullName,
            user.Title,
            imageStorage.GetProfilePhotoUrl(user.ProfilePhotoPath),
            company?.Name,
            CanChangePhoto: company is not null);

        // Şirketsiz hesap (uygulama sahibi): kişisel, iş, özlük ve bant yok
        ProfilePersonalResult? personal = null;
        ProfileWorkResult? work = null;
        EmployeeDocumentsResult? documents = null;
        ProfileHrChangeResult? hrChange = null;

        if (company is not null)
        {
            EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
            personal = BuildPersonal(profile);
            work = await BuildWorkAsync(user, profile);
            documents = await documentsReader.ReadAsync(user.Id);
            hrChange = await GetHrChangeAsync(user.Id, now, cancellationToken);
        }

        return BaseResult<MyProfileResult>.Success(new MyProfileResult(
            header,
            await BuildSecurityAsync(user, now, cancellationToken),
            personal,
            work,
            documents,
            BuildNotifications(user),
            new ProfileKvkkResult(user.KvkkVersionAcceptedAt ?? user.KvkkAcceptedAt, user.KvkkAcceptedVersion, KvkkNotice.CurrentVersion),
            hrChange));
    }

    // 24 saat kuralı: telefon değiştiyse e-posta, e-posta değiştiyse telefon bekler (P6, P7)
    private async Task<ProfileSecurityResult> BuildSecurityAsync(AppUser user, DateTime now, CancellationToken cancellationToken)
    {
        // "Telefonun ... tarihinde değişecek" bandı: numarayı kimin yazdığı işlem kaydından okunur
        AuditLog? pendingChange = user.PendingPhoneNumber is null
            ? null
            : await auditLogStore.GetLatestAsync(AuditEvents.PhoneChangeScheduled.Code, user.Id, cancellationToken);


        return new ProfileSecurityResult(
            user.LoginName,
            user.PasswordChangedAt,
            user.Email,
            ContactMask.Phone(user.PhoneNumber),
            AvailableAfter(user.PhoneChangedAt, EmailChangeGuard.Cooldown, now),
            AvailableAfter(user.EmailChangedAt, PhoneChangeGuard.Cooldown, now),
            user.PendingPhoneNumber is null ? null : ContactMask.Phone(user.PendingPhoneNumber),
            user.PendingPhoneEffectiveAt,
            pendingChange?.ActorName,
            pendingChange is null ? null : DisplayNames.ForRole(pendingChange.ActorRole));

    }

    private static DateTime? AvailableAfter(DateTime? changedAt, TimeSpan cooldown, DateTime now)
    {
        if (changedAt is not DateTime value)
        {
            return null;
        }

        DateTime availableAt = value + cooldown;
        return availableAt > now ? availableAt : null;
    }

    private static ProfilePersonalResult BuildPersonal(EmployeeProfile? profile)
    {
        return new ProfilePersonalResult(
            ContactMask.NationalId(profile?.NationalId),
            profile?.BirthDate,
            profile?.EmergencyContactName,
            profile?.EmergencyContactRelation);
    }

    private async Task<ProfileWorkResult> BuildWorkAsync(AppUser user, EmployeeProfile? profile)
    {
        Department? department = user.DepartmentId is Guid departmentId
            ? await departmentRepository.GetByIdAsync(departmentId)
            : null;

        // Yöneticin: departmanın yöneticisi (kişi kendisi yöneticiyse gösterilmez)
        string? managerName = null;
        if (department?.ManagerId is Guid managerId && managerId != user.Id)
        {
            AppUser? manager = await userManager.FindByIdAsync(managerId.ToString());
            managerName = manager?.FullName;
        }

        return new ProfileWorkResult(
            department?.Name,
            department?.Floor,
            user.Title,
            managerName,
            profile?.StartDate,
            profile?.ContractType,
            profile?.WorkType,
            profile?.ContractEndDate,
            profile?.AnnualLeaveDays);
    }

    private static ProfileNotificationSettings BuildNotifications(AppUser user)
    {
        return new ProfileNotificationSettings(
            user.MessageSoundEnabled,
            user.MeetingAlertsEnabled,
            user.MuteDuringMeetings,
            user.DesktopNotificationsEnabled,
            user.NotificationSoundEnabled);
    }

    // Son 7 günde başkasının (İK ya da müdür) yaptığı telefon / e-posta değişikliği. Kişinin kendi değişikliği bant çıkarmaz.
    private async Task<ProfileHrChangeResult?> GetHrChangeAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        AuditLog? log = await auditLogStore.GetLatestByOthersAsync(ContactChangeEvents, userId, now - HrChangeBannerWindow, cancellationToken);
        if (log is null)
        {
            return null;
        }

        string changedField = log.EventCode == AuditEvents.PhoneChanged.Code ? "PhoneNumber" : "Email";
        return new ProfileHrChangeResult(changedField, log.ActorName, DisplayNames.ForRole(log.ActorRole), log.OccurredAt);
    }
}