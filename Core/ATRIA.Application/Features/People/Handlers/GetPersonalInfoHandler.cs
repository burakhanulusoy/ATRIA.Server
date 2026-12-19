using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class GetPersonalInfoHandler(
    UserManager<AppUser> userManager,
    IRepository<EmployeeProfile> profileRepository,
    IAuditLogStore auditLogStore,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetPersonalInfoQuery, BaseResult<PersonalInfoResult>>
{
    public async Task<BaseResult<PersonalInfoResult>> Handle(GetPersonalInfoQuery request, CancellationToken cancellationToken)
    {
        // Şirket kontrolü elle (AppUser'da şirket filtresi yok)
        AppUser? user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<PersonalInfoResult>.NotFound("Kişi bulunamadı.");
        }

        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);

        // Önce kullanıcıdan yeni bir sonuç oluştur, sonra profilin alanlarını AYNI sonucun üstüne yaz
        PersonalInfoResult result = mapper.Map<PersonalInfoResult>(user);
        if (profile is not null)
        {
            mapper.Map(profile, result);
        }

        // Hesap güvenliğe alındıysa bant (Profilim P8): bildirim numarası ve kaynak e-posta işlem kaydından
        if (user.SecuredAt is DateTime securedAt)
        {
            result.Secured = await BuildSecuredInfoAsync(user.Id, securedAt, cancellationToken);
        }

        return BaseResult<PersonalInfoResult>.Success(result);
    }

    private async Task<SecuredAccountInfo> BuildSecuredInfoAsync(Guid userId, DateTime securedAt, CancellationToken cancellationToken)
    {
        AuditLog? log = await auditLogStore.GetLatestAsync(AuditEvents.SuspiciousActivityReported.Code, userId, cancellationToken);
        if (log is null)
        {
            return new SecuredAccountInfo(securedAt, null, null);
        }

        string? sourceTitle = log.Details.FirstOrDefault(d => d.Label == SecureAccountMessages.SourceDetailLabel)?.Value;
        return new SecuredAccountInfo(securedAt, AuditLogItemMapper.FormatNumber(log.Number, log.OccurredAt), sourceTitle);
    }
}