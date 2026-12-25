using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Handlers;

public class SetInitialPasswordCommandHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IJwtService jwtService,
    IRepository<Company> companyRepository,
    IImageStorage imageStorage,
    WaitingApprovalsNotifier waitingApprovals,
    IAuditLog auditLog)
    : IRequestHandler<SetInitialPasswordCommand, BaseResult<LoginResult>>
{
    public async Task<BaseResult<LoginResult>> Handle(SetInitialPasswordCommand request, CancellationToken cancellationToken)
    {
        // 1) Kim? Token'dan.
        AppUser? user = await FindCurrentUserAsync();
        if (user == null)
        {
            return BaseResult<LoginResult>.Unauthorized("Oturum bulunamadı. Lütfen tekrar giriş yapın.");
        }

        // 2) Bu ekran sadece İLK girişte. Şifresini zaten belirlemiş biri buradan değiştiremez
        //    (sonradan şifre değiştirme profil ekranında; orada mevcut şifre de istenecek).
        if (user.Status != AccountStatus.PendingFirstLogin)
        {
            return BaseResult<LoginResult>.Fail("Şifren zaten belirlenmiş. Şifreni profil ekranından değiştirebilirsin.");
        }

        // 3) Sıra: önce KVKK, sonra şifre (filmdeki akış).
        if (!KvkkNotice.IsAcceptedBy(user))
        {
            return BaseResult<LoginResult>.Fail("Önce KVKK aydınlatma metnini onaylamalısın.");
        }

        // 4) TASARIM KURALI: "Geçici şifreden farklı". Yeni şifre, mevcut (geçici) şifreyle aynıysa reddet.
        //    CheckPasswordAsync bunu bize söyler: yeni şifreyi hash'leyip mevcut hash ile karşılaştırır.
        bool sameAsTemporary = await userManager.CheckPasswordAsync(user, request.NewPassword);
        if (sameAsTemporary)
        {
            return BaseResult<LoginResult>.Fail("NewPassword", "Yeni şifre geçici şifreden farklı olmalı.");
        }

        // 5) Identity'nin şifre kurallarıyla da kontrol et (son savunma hattı; validator zaten Türkçe kontrol etti).
        foreach (var passwordValidator in userManager.PasswordValidators)
        {
            IdentityResult validationResult = await passwordValidator.ValidateAsync(userManager, user, request.NewPassword);
            if (!validationResult.Succeeded)
            {
                return BaseResult<LoginResult>.Fail(validationResult.Errors);
            }
        }

        // 6) Şifreyi değiştir ve hesabı "Aktif" yap.
        //    PasswordHasher: şifreyi geri döndürülemez şekilde hash'ler (düz şifre asla kaydedilmez).
        //    Neden ChangePasswordAsync değil? O metot mevcut şifreyi de ister; tasarımda yeni şifre + tekrarı var.
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, request.NewPassword);
        user.Status = AccountStatus.Active;


        // Şirket "Kurulumda" ise (yeni kurulan şirketin müdürü ilk girişini şimdi tamamladı) artık "Aktif" olur.
        // Aşağıdaki UpdateSecurityStampAsync aynı DbContext'i kaydettiği için şirket de şifreyle birlikte yazılır.
        await ActivateCompanyIfInSetupAsync(user.CompanyId);

        // İşlem kaydı. Aşağıdaki UpdateSecurityStampAsync aynı DbContext'in SaveChanges'ini çağırır;
        // kayıt şifreyle birlikte yazılır: ikisi birlikte kaydedilir ya da hiçbiri.
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.InitialPasswordSet,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            CompanyId = user.CompanyId,
            ActorUserId = user.Id
        }, cancellationToken);

        // UpdateSecurityStampAsync: kullanıcının "güvenlik damgasını" yeniler ve kullanıcıyı KAYDEDER
        // (PasswordHash ve Status da bu kayıtla yazılır). Identity'de şifre değişince damganın yenilenmesi kuraldır.
        await userManager.UpdateSecurityStampAsync(user);

        // İlk girişini yapan kişi artık izin onaylayabilir: bekleyen talepler onun ziline geçer
        if (user.CompanyId is Guid companyId)
        {
            await waitingApprovals.RefreshAsync(companyId);
        }


        // 7) Artık her şey tamam: "setupRequired" işareti OLMAYAN tam token.
        LoginResult result = await LoginResultBuilder.BuildAsync(user, userManager, jwtService, companyRepository, imageStorage);
        return BaseResult<LoginResult>.Success(result);
    }

    private async Task ActivateCompanyIfInSetupAsync(Guid? companyId)
    {
        if (companyId is null)
        {
            return;
        }

        Company? company = await companyRepository.GetByIdAsync(companyId.Value);
        if (company is not null && company.Status == CompanyStatus.Setup)
        {
            company.Status = CompanyStatus.Active;
            companyRepository.Update(company);
        }
    }

    private async Task<AppUser?> FindCurrentUserAsync()
    {
        Guid? userId = currentUser.UserId;
        if (userId == null)
        {
            return null;
        }

        return await userManager.FindByIdAsync(userId.Value.ToString());
    }
}