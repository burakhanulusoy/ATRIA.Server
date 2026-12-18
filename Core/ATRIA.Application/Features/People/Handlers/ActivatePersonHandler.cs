using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class ActivatePersonHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    IRepository<Department> departmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    IRepository<EmployeeDocument> documentRepository,
    IUserReadService userReadService,
    IEmailService emailService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<ActivatePersonCommand, BaseResult<ActivatePersonResult>>
{
    public async Task<BaseResult<ActivatePersonResult>> Handle(ActivatePersonCommand request, CancellationToken cancellationToken)
    {
        // ---------- 1) KİŞİ ----------
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<ActivatePersonResult>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status != AccountStatus.Draft)
        {
            return BaseResult<ActivatePersonResult>.Conflict("Bu kişinin hesabı zaten açılmış.");
        }

        Company? company = await companyRepository.GetByIdAsync(user.CompanyId.Value);
        if (company is null)
        {
            return BaseResult<ActivatePersonResult>.NotFound("Şirket bulunamadı.");
        }

        // ---------- 2) EKSİKLER (hepsi birden) ----------
        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
        IList<string> roles = await userManager.GetRolesAsync(user);
        string? role = roles.FirstOrDefault();
        var documents = await documentRepository.GetWhereAsync(d => d.UserId == user.Id && d.IsCurrent);

        List<ValidationFailure> failures = FindMissingInformation(user, profile, role, documents);
        if (failures.Count > 0)
        {
            // Mevcut Fail(ValidationFailure listesi) metodu: 400 ve her eksik ayrı bir hata satırı
            return BaseResult<ActivatePersonResult>.Fail(failures);
        }


        // Telefon taslakta kaydedilirken kontrol edildi; hesap açılırken bir kez daha bakılır (o arada başkasına verilmiş olabilir)
        if (await userReadService.IsPhoneNumberTakenAsync(company.Id, user.PhoneNumber!, user.Id, cancellationToken))
        {
            return BaseResult<ActivatePersonResult>.Fail(nameof(user.PhoneNumber), PhoneNumberMessages.Taken, ErrorType.Conflict);
        }

        // ---------- 3) YER VAR MI? ----------
        // Eksik kontrolü DepartmentId'nin dolu olduğunu garanti etti
        Department? department = await departmentRepository.GetByIdAsync(user.DepartmentId!.Value, d => d.Users, d => d.Manager);
        if (department is null)
        {
            return BaseResult<ActivatePersonResult>.NotFound("Departman bulunamadı.");
        }

        int departmentSeats = department.Users.Count(u =>
            u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin);
        if (departmentSeats >= department.Capacity)
        {
            return BaseResult<ActivatePersonResult>.Conflict(
                $"{department.Name} departmanı dolu ({department.Capacity} kişi). Kapasiteyi Departmanlar sayfasından artırabilirsiniz.");
        }

        int companySeats = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken);
        if (companySeats >= company.UserLimit)
        {
            return BaseResult<ActivatePersonResult>.Conflict(
                $"Şirketinizin kullanıcı sınırına ulaşıldı ({company.UserLimit} kişi). Paketinizi yükseltmek için Atria ile iletişime geçin.");
        }

        // ---------- 4) GİRİŞ BİLGİLERİ ----------
        string loginName = await FindAvailableLoginNameAsync(company.Code, user.FirstName, user.LastName);
        string temporaryPassword = TemporaryPasswordGenerator.Create();

        user.LoginName = loginName;
        user.UserName = $"{company.Code}:{loginName}";      // Giriş bu adla yapılır: "ABC-4821:onur.demirtas"
        user.Status = AccountStatus.PendingFirstLogin;     // İlk girişte KVKK onayı + şifre değiştirme istenir

        // ---------- 5) KAYIT + E-POSTA (tek transaction) ----------
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // İşlem kaydı: hesapla aynı işlemde yazılır; e-posta gönderilemezse ikisi de geri alınır
            await auditLog.AddAsync(BuildAuditEntry(user, department, role, loginName), cancellationToken);
            // Şifreyi ekler (hash'leyerek) ve kullanıcıyı kaydeder (UserName, LoginName, Status da kaydedilir)
            (await userManager.AddPasswordAsync(user, temporaryPassword)).EnsureSucceeded();

            // Departman yöneticisi seçildiyse yöneticilik şimdi devredilir (taslakta devredilmemişti)
            if (role == RoleNames.DepartmentManager && department.ManagerId != user.Id)
            {
                if (department.Manager is not null)
                {
                    await DemoteToEmployeeAsync(department.Manager);
                }

                department.ManagerId = user.Id;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            // SON İŞ: e-posta. Gönderilemezse exception -> commit yapılmaz -> hesap açılmamış olur.
            var email = new LoginCredentialsEmail(
                ToEmail: user.Email!,
                FullName: user.FullName,
                CompanyName: company.Name,
                CompanyCode: company.Code,
                LoginName: loginName,
                TemporaryPassword: temporaryPassword);

            await emailService.SendAccountCreatedAsync(email, cancellationToken);
        }, cancellationToken);

        return BaseResult<ActivatePersonResult>.Success(new ActivatePersonResult(user.Id, loginName, user.Email!));
    }

    // Hesap açmak için gereken her şey. Taslakta boş bırakılabilen alanlar burada ZORUNLU.
    private static List<ValidationFailure> FindMissingInformation(
        AppUser user, EmployeeProfile? profile, string? role, IEnumerable<EmployeeDocument> documents)
    {
        var failures = new List<ValidationFailure>();

        // Kişisel bilgiler
        if (string.IsNullOrEmpty(user.PhoneNumber))
        {
            failures.Add(new ValidationFailure("PhoneNumber", "Cep telefonu eksik."));
        }

        if (profile is null || profile.NationalId is null)
        {
            failures.Add(new ValidationFailure("NationalId", "T.C. kimlik numarası eksik."));
        }

        if (profile is null || profile.BirthDate is null)
        {
            failures.Add(new ValidationFailure("BirthDate", "Doğum tarihi eksik."));
        }

        if (profile is null || profile.Address is null)
        {
            failures.Add(new ValidationFailure("Address", "Adres eksik."));
        }

        if (profile is null || profile.EmergencyContactName is null || profile.EmergencyContactRelation is null || profile.EmergencyContactPhone is null)
        {
            failures.Add(new ValidationFailure("EmergencyContact", "Acil durumda aranacak kişinin bilgileri eksik."));
        }

        // İş bilgileri
        if (user.DepartmentId is null)
        {
            failures.Add(new ValidationFailure("DepartmentId", "Departman seçilmedi."));
        }

        if (string.IsNullOrEmpty(user.Title))
        {
            failures.Add(new ValidationFailure("Title", "Ünvan eksik."));
        }

        if (role is null)
        {
            failures.Add(new ValidationFailure("Role", "Rol seçilmedi."));
        }

        if (profile is null || profile.StartDate is null)
        {
            failures.Add(new ValidationFailure("StartDate", "İşe başlama tarihi eksik."));
        }

        if (profile is null || profile.WorkType is null)
        {
            failures.Add(new ValidationFailure("WorkType", "Çalışma şekli seçilmedi."));
        }

        if (profile is null || profile.ContractType is null)
        {
            failures.Add(new ValidationFailure("ContractType", "Sözleşme türü seçilmedi."));
        }
        else if (profile.ContractType == ContractType.FixedTerm && profile.ContractEndDate is null)
        {
            failures.Add(new ValidationFailure("ContractEndDate", "Belirli süreli sözleşmenin bitiş tarihi eksik."));
        }

        // Zorunlu belgeler
        foreach (DocumentType requiredType in DocumentTypeRules.RequiredTypes)
        {
            if (!documents.Any(d => d.Type == requiredType))
            {
                failures.Add(new ValidationFailure("Documents", $"{DocumentTypeNames.Get(requiredType)} yüklenmedi."));
            }
        }

        // Sağlık raporunun süresi dolmamış olmalı
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        EmployeeDocument? healthReport = documents.FirstOrDefault(d => d.Type == DocumentType.HealthReport);
        if (healthReport is not null && healthReport.ExpiresOn <= today)
        {
            failures.Add(new ValidationFailure("Documents", "İşe giriş sağlık raporunun süresi dolmuş. Yenisini yükleyin."));
        }

        return failures;
    }

    // Şirkette boş olan ilk kullanıcı adı: ahmet.yilmaz, yoksa ahmet.yilmaz2, ahmet.yilmaz3...
    private async Task<string> FindAvailableLoginNameAsync(string companyCode, string firstName, string lastName)
    {
        string baseName = LoginNameGenerator.CreateBase(firstName, lastName);

        for (int number = 1; number <= 99; number++)
        {
            string candidate = LoginNameGenerator.WithNumber(baseName, number);

            // UserName "ŞİRKETKODU:kullanıcıadı" olduğu için bu arama zaten sadece bu şirkette bakar
            if (await userManager.FindByNameAsync($"{companyCode}:{candidate}") is null)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"'{baseName}' için boş kullanıcı adı bulunamadı.");
    }

    // ChangeDepartmentManager'daki kuralın aynısı: departman yöneticisiyse çalışan yap
    private async Task DemoteToEmployeeAsync(AppUser oldManager)
    {
        if (await userManager.IsInRoleAsync(oldManager, RoleNames.DepartmentManager))
        {
            (await userManager.RemoveFromRoleAsync(oldManager, RoleNames.DepartmentManager)).EnsureSucceeded();
            (await userManager.AddToRoleAsync(oldManager, RoleNames.Employee)).EnsureSucceeded();
        }
    }


    // Kayıtta kullanıcı adı, rol ve departman; departman yöneticisi olarak açıldıysa önceki yönetici.
    // İK hesabı açıldıysa Kritik (geniş yetki devreye giriyor).
    private static AuditEntry BuildAuditEntry(AppUser user, Department department, string? role, string loginName)
    {
        var details = new List<AuditLogDetail>
        {
            new() { Label = "Kullanıcı adı", Value = loginName },
            new() { Label = "Rol", Value = DisplayNames.ForRole(role) },
            new() { Label = "Departman", Value = department.Name }
        };

        if (role == RoleNames.DepartmentManager && department.Manager is not null && department.Manager.Id != user.Id)
        {
            details.Add(new AuditLogDetail { Label = "Önceki departman yöneticisi", Value = $"{department.Manager.FullName}, artık Çalışan" });
        }

        return new AuditEntry
        {
            Event = AuditEvents.AccountActivated,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = department.Name,
            Details = details,
            Severity = role == RoleNames.HumanResources ? AuditSeverity.Critical : null
        };
    }
}