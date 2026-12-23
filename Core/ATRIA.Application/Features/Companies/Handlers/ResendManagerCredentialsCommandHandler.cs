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

// Uygulama sahibi müdüre yeni geçici şifre gönderir; yanlış yazılan ya da başkasının değiştirdiği e-posta ve telefon burada
// düzeltilir. Hesabını güvenliğe alan müdürün hesabını da bu açar: İK açabilseydi, müdürün e-postasını değiştiren İK geçici
// şifreyi kendine gönderebilirdi. Kural: ManagerCredentialRules.
// Şifre, düzeltmeler, hesabın açılması ve işlem kaydı tek işlemde; e-posta gidemezse hiçbiri kaydedilmez.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class ResendManagerCredentialsCommandHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    ICompanyAdminStore companyAdminStore,
    IUserReadService userReadService,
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

        CompanyManagerRow? managerRow = await companyAdminStore.GetFirstManagerAsync(company.Id, cancellationToken);
        AppUser? manager = managerRow is null ? null : await userManager.FindByIdAsync(managerRow.Id.ToString());
        if (manager is null)
        {
            return BaseResult<string>.NotFound(CompanyMessages.ManagerNotFound);
        }

        bool reopensSecured = manager.SecuredAt is not null;
        if (!ManagerCredentialRules.CanSend(company.Status, manager.Status, reopensSecured))
        {
            return BaseResult<string>.Conflict(company.Status == CompanyStatus.Suspended
                ? CompanyMessages.CompanySuspended
                : CompanyMessages.ManagerActive);
        }

        bool identityCheckRequired = ManagerCredentialRules.RequiresIdentityCheck(company.Status, reopensSecured);
        if (identityCheckRequired && !request.IdentityVerified)
        {
            return BaseResult<string>.Fail(nameof(request.IdentityVerified), CompanyMessages.IdentityNotVerified);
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

        // Yeni numara verildiyse ve farklıysa: şirkette başka hesapta olmamalı
        string? newPhone = string.IsNullOrWhiteSpace(request.ManagerPhone) ? null : request.ManagerPhone.Trim();
        bool phoneChanged = newPhone is not null && newPhone != manager.PhoneNumber;

        if (phoneChanged && await userReadService.IsPhoneNumberTakenAsync(company.Id, newPhone!, manager.Id, cancellationToken))
        {
            return BaseResult<string>.Fail(nameof(request.ManagerPhone), PhoneNumberMessages.Taken, ErrorType.Conflict);
        }

        string temporaryPassword = TemporaryPasswordGenerator.Create();

        var details = new List<AuditLogDetail>
        {
            new() { Label = "E-posta adresi düzeltildi", Value = AuditValueFormat.YesNo(emailChanged) },
            new() { Label = "Telefon düzeltildi", Value = AuditValueFormat.YesNo(phoneChanged) }
        };

        if (reopensSecured)
        {
            details.Add(new AuditLogDetail { Label = "Hesap", Value = "Güvenliğe alınmış hesap açıldı" });
        }

        if (identityCheckRequired)
        {
            details.Add(new AuditLogDetail { Label = "Kimlik doğrulandı", Value = AuditValueFormat.YesNo(true) });
        }

        // Adres ve numara kayda yazılmaz (müdür bu kaydı sonra kendi şirketinin işlem kaydında görür)
        var auditEntry = new AuditEntry
        {
            Event = AuditEvents.ManagerCredentialsResent,
            TargetType = AuditTargetType.Person,
            TargetId = manager.Id,
            TargetName = manager.FullName,
            TargetDetail = company.Name,
            Details = details,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        };

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await auditLog.AddAsync(auditEntry, cancellationToken);

            // Bu alanlar aşağıdaki şifre kaydıyla birlikte yazılır
            manager.ClearPendingPhone();   // Şirketten yazılmış bekleyen bir numara varsa geçersiz
            if (reopensSecured)
            {
                manager.SecuredAt = null;
                manager.Status = AccountStatus.PendingFirstLogin;
            }

            if (phoneChanged)
            {
                manager.PhoneNumber = newPhone;
                manager.PhoneChangedAt = DateTime.UtcNow;
            }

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

            if (identityCheckRequired)
            {
                await emailService.SendTemporaryPasswordResetAsync(email, cancellationToken);   // "Geçici şifreniz yenilendi"
            }
            else
            {
                await emailService.SendAccountCreatedAsync(email, cancellationToken);           // "Atria hesabınız hazır"
            }
        }, cancellationToken);

        return BaseResult<string>.Success(manager.Email!);
    }
}