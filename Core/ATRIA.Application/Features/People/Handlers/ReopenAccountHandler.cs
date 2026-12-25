using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

// Kapatılan hesabı yeniden açar: yanlışlıkla kapatıldı ya da kişi işe geri döndü. Kullanıcı adı, özlük dosyası ve geçmişi aynı kalır.
// Yeni geçici şifre e-postayla gider, kişi ilk girişteki gibi kendi şifresini belirler. İptal edilen izinleri geri gelmez.
public class ReopenAccountHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
    IUserReadService userReadService,
    SeatChecker seatChecker,
    TemporaryPasswordSetter temporaryPasswords,
    TrustedDeviceService trustedDevices,
    PersonNotifier personNotifier,
    IEmailService emailService,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ReopenAccountCommand, BaseResult<string>>
{
    public async Task<BaseResult<string>> Handle(ReopenAccountCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<string>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status != AccountStatus.Closed)
        {
            return BaseResult<string>.Conflict("Bu hesap kapalı değil.");
        }

        // İK hesabını sadece müdür kapatabildiği gibi, sadece müdür açar
        string? role = (await userManager.GetRolesAsync(user)).FirstOrDefault();
        if (role == RoleNames.HumanResources && !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<string>.Forbidden("İnsan Kaynakları hesabını sadece müdür yeniden açabilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(user.CompanyId.Value);
        if (company is null)
        {
            return BaseResult<string>.NotFound("Şirket bulunamadı.");
        }

        // ---------- YER VE TELEFON ----------
        // Kişinin eski departmanı bu arada silinmiş olabilir: o zaman yeni departman seçilmeli
        Guid? departmentId = request.DepartmentId ?? user.DepartmentId;
        Department? department = departmentId is Guid id ? await departmentRepository.GetByIdAsync(id, d => d.Users) : null;
        if (department is null)
        {
            return BaseResult<string>.Fail(
                nameof(request.DepartmentId), "Kişinin departmanı artık yok. Hesabı açmak için bir departman seçin.", ErrorType.Conflict);
        }

        string? seatProblem = await seatChecker.FindProblemAsync(company, department, cancellationToken);
        if (seatProblem is not null)
        {
            return BaseResult<string>.Conflict(seatProblem);
        }

        // Kapalı hesabın numarası boşta sayılır, bu arada başka birine verilmiş olabilir: o zaman yeni numara yazılmalı
        string? phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? user.PhoneNumber : request.PhoneNumber;
        if (phoneNumber is null)
        {
            return BaseResult<string>.Fail(nameof(request.PhoneNumber), PhoneNumberMessages.Required);
        }

        if (await userReadService.IsPhoneNumberTakenAsync(company.Id, phoneNumber, user.Id, cancellationToken))
        {
            return BaseResult<string>.Fail(nameof(request.PhoneNumber), PhoneNumberMessages.Taken, ErrorType.Conflict);
        }

        // ---------- AÇ ----------
        DateTime now = DateTime.UtcNow;
        bool phoneChanged = phoneNumber != user.PhoneNumber;
        if (phoneChanged)
        {
            user.PhoneNumber = phoneNumber;
            user.PhoneChangedAt = now;
        }

        user.DepartmentId = department.Id;
        user.Status = AccountStatus.PendingFirstLogin;   // Geçici şifreyle girer, kendi şifresini belirler
        user.SecuredAt = null;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await auditLog.AddAsync(BuildAuditEntry(user, department, role, phoneChanged), cancellationToken);
            await trustedDevices.RevokeAllAsync(user.Id, now, cancellationToken);   // Kapanmadan önce güvendiği cihazlar geçersiz

            // Yöneticiliği hesap kapanırken bitti: Çalışan olarak döner, gerekirse Departmanlar'dan yeniden yönetici seçilir
            if (role == RoleNames.DepartmentManager)
            {
                (await userManager.RemoveFromRoleAsync(user, RoleNames.DepartmentManager)).EnsureSucceeded();
                (await userManager.AddToRoleAsync(user, RoleNames.Employee)).EnsureSucceeded();
            }

            string temporaryPassword = await temporaryPasswords.SetAsync(user);

            // SON İŞ: e-posta. Gönderilemezse hesap kapalı kalır (transaction geri alınır).
            var email = new LoginCredentialsEmail(
                ToEmail: user.Email!,
                FullName: user.FullName,
                CompanyName: company.Name,
                CompanyCode: company.Code,
                LoginName: user.LoginName!,
                TemporaryPassword: temporaryPassword);

            await emailService.SendAccountCreatedAsync(email, cancellationToken);
        }, cancellationToken);

        await personNotifier.JoinedAsync(user, department);

        return BaseResult<string>.Success(user.Email!);
    }

    // İK hesabı açıldıysa Kritik (geniş yetki yeniden devreye giriyor)
    private static AuditEntry BuildAuditEntry(AppUser user, Department department, string? role, bool phoneChanged)
    {
        string roleText = role == RoleNames.DepartmentManager
            ? $"{DisplayNames.ForRole(RoleNames.Employee)} (önceden {DisplayNames.ForRole(role)})"
            : DisplayNames.ForRole(role);

        var details = new List<AuditLogDetail>
        {
            new() { Label = "Departman", Value = department.Name },
            new() { Label = "Rol", Value = roleText }
        };

        if (phoneChanged)
        {
            details.Add(new AuditLogDetail { Label = "Telefon", Value = "Yeni numara yazıldı" });
        }

        return new AuditEntry
        {
            Event = AuditEvents.AccountReopened,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = department.Name,
            Details = details,
            Severity = role == RoleNames.HumanResources ? AuditSeverity.Critical : null
        };
    }
}