using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Companies.Handlers;

// Şirket Kurulumda iken müdüre yeni geçici şifre ("Atria hesabınız hazır" e-postası yeniden). E-posta yanlış yazıldıysa
// burada düzeltilir. Şirket Aktif olunca bu iş şirketin müdürünün ve İK'nın (Kişiler > Geçici şifre gönder).
// Şifre, e-posta düzeltmesi ve işlem kaydı tek işlemde; e-posta gidemezse hiçbiri kaydedilmez, eski şifre geçerli kalır.
public class ResendManagerCredentialsCommandHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    ICompanyAdminStore companyAdminStore,
    IAuditLog auditLog,
    IEmailService emailService,
    IUnitOfWork unitOfWork) : IRequestHandler<ResendManagerCredentialsCommand, BaseResult<string>>
{
    public async Task<BaseResult<string>> Handle(ResendManagerCredentialsCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<string>.NotFound(CompanyMessages.NotFound);
        }

        if (company.Status != CompanyStatus.Setup)
        {
            return BaseResult<string>.Conflict(CompanyMessages.NotInSetup);
        }

        CompanyManagerRow? managerRow = await companyAdminStore.GetFirstManagerAsync(company.Id, cancellationToken);
        AppUser? manager = managerRow is null || managerRow.Status != AccountStatus.PendingFirstLogin
            ? null
            : await userManager.FindByIdAsync(managerRow.Id.ToString());

        if (manager is null)
        {
            return BaseResult<string>.NotFound(CompanyMessages.NoPendingManager);
        }

        // Yeni adres verildiyse ve farklıysa: bütün Atria'da tek olmalı
        string? newEmail = string.IsNullOrWhiteSpace(request.ManagerEmail) ? null : request.ManagerEmail.Trim().ToLowerInvariant();
        bool emailChanged = newEmail is not null && !string.Equals(newEmail, manager.Email, StringComparison.OrdinalIgnoreCase);

        if (emailChanged)
        {
            AppUser? owner = await userManager.FindByEmailAsync(newEmail!);
            if (owner is not null && owner.Id != manager.Id)
            {
                return BaseResult<string>.Fail(nameof(request.ManagerEmail), CompanyMessages.EmailTaken, ErrorType.Conflict);
            }
        }

        string temporaryPassword = TemporaryPasswordGenerator.Create();

        // Adresler kayda yazılmaz (müdür bu kaydı sonra kendi şirketinin işlem kaydında görür)
        var auditEntry = new AuditEntry
        {
            Event = AuditEvents.ManagerCredentialsResent,
            TargetType = AuditTargetType.Person,
            TargetId = manager.Id,
            TargetName = manager.FullName,
            TargetDetail = company.Name,
            Details = [new AuditLogDetail { Label = "E-posta adresi düzeltildi", Value = AuditValueFormat.YesNo(emailChanged) }],
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        };

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await auditLog.AddAsync(auditEntry, cancellationToken);

            // SetEmailAsync: adresi ve normalize halini yazar, damgayı yeniler ve kaydeder (işlem kaydı da bu kayıtla yazılır)
            if (emailChanged)
            {
                (await userManager.SetEmailAsync(manager, newEmail)).EnsureSucceeded();
            }

            // Eski geçici şifre artık çalışmaz; kilitliyse kilit açılır
            (await userManager.RemovePasswordAsync(manager)).EnsureSucceeded();
            (await userManager.AddPasswordAsync(manager, temporaryPassword)).EnsureSucceeded();
            (await userManager.SetLockoutEndDateAsync(manager, null)).EnsureSucceeded();
            (await userManager.ResetAccessFailedCountAsync(manager)).EnsureSucceeded();

            // SON İŞ: e-posta. Gönderilemezse exception -> commit yapılmaz.
            var email = new LoginCredentialsEmail(
                ToEmail: manager.Email!,
                FullName: manager.FullName,
                CompanyName: company.Name,
                CompanyCode: company.Code,
                LoginName: manager.LoginName!,
                TemporaryPassword: temporaryPassword);

            await emailService.SendAccountCreatedAsync(email, cancellationToken);
        }, cancellationToken);

        return BaseResult<string>.Success(manager.Email!);
    }
}