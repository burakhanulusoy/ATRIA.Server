using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

// İK, ilk girişini yapmamış kişiye yeni bir geçici şifre gönderir. Eski geçici şifre geçersiz olur, kilit açılır.
// Güvenliğe alınmış hesabı (Profilim P8) da bu açar: SecuredAt boşalır, durum İlk giriş bekleniyor olur,
// kişi geçici şifreyle girip kendi şifresini belirler. Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class ResendTemporaryPasswordHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IEmailService emailService,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ResendTemporaryPasswordCommand, BaseResult<string>>
{
    public async Task<BaseResult<string>> Handle(ResendTemporaryPasswordCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<string>.NotFound("Kişi bulunamadı.");
        }

        // Müdürün geçici şifresini sadece uygulama sahibi gönderir (ResendManagerCredentialsCommandHandler):
        // müdürün e-postasını değiştiren İK, şifreyi kendine gönderemesin
        if (await userManager.IsInRoleAsync(user, RoleNames.Manager))
        {
            return BaseResult<string>.Forbidden(ManagerAccountMessages.PasswordByPlatform);
        }


        // İlk girişini yapan kişi kendi şifresini belirlemiştir; ona geçici şifre gönderilmez
        // (unutursa "Şifremi unuttum" akışı kullanılacak). İstisna: hesabı güvenliğe alınmış kişi (kapatılmamışsa).
        bool reopensSecured = user.SecuredAt is not null
            && user.Status is AccountStatus.Active or AccountStatus.PendingFirstLogin;

        if (user.Status != AccountStatus.PendingFirstLogin && !reopensSecured)
        {
            return BaseResult<string>.Conflict("Geçici şifre sadece ilk girişini yapmamış ya da hesabı güvenliğe alınmış kişilere gönderilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(user.CompanyId.Value);
        if (company is null)
        {
            return BaseResult<string>.NotFound("Şirket bulunamadı.");
        }

        string temporaryPassword = TemporaryPasswordGenerator.Create();


        // İşlem kaydı: kilitliyse kilit de açılacak, kayda yazılır. Kayıt şifreyle aynı işlemde yazılır;
        // e-posta gönderilemezse ikisi de geri alınır.
        var details = new List<AuditLogDetail>();
        if (await userManager.IsLockedOutAsync(user))
        {
            details.Add(new AuditLogDetail { Label = "Kilit", Value = "Hesap kilidi de açıldı" });
        }

        if (reopensSecured)
        {
            details.Add(new AuditLogDetail { Label = "Hesap", Value = "Güvenliğe alınmış hesap açıldı" });
        }

        var auditEntry = new AuditEntry
        {
            Event = AuditEvents.TemporaryPasswordResent,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = await personDescriber.DescribeAsync(user),
            Details = details
        };

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await auditLog.AddAsync(auditEntry, cancellationToken);

            // Güvenliğe alınmış hesap açılır; alanlar aşağıdaki şifre kaydıyla birlikte yazılır
            if (reopensSecured)
            {
                user.SecuredAt = null;
                user.Status = AccountStatus.PendingFirstLogin;
            }

            // Eski şifreyi kaldır, yenisini ekle: eski geçici şifre artık çalışmaz
            (await userManager.RemovePasswordAsync(user)).EnsureSucceeded();
            (await userManager.AddPasswordAsync(user, temporaryPassword)).EnsureSucceeded();

            // Yanlış denemelerden dolayı kilitlendiyse kilidi aç, sayacı sıfırla
            (await userManager.SetLockoutEndDateAsync(user, null)).EnsureSucceeded();
            (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded();

            // SON İŞ: e-posta. Gönderilemezse eski şifre geçerli kalır (transaction geri alınır).
            var email = new LoginCredentialsEmail(
                ToEmail: user.Email!,
                FullName: user.FullName,
                CompanyName: company.Name,
                CompanyCode: company.Code,
                LoginName: user.LoginName!,
                TemporaryPassword: temporaryPassword);

            await emailService.SendTemporaryPasswordResetAsync(email, cancellationToken);
        }, cancellationToken);

        return BaseResult<string>.Success(user.Email!);
    }
}