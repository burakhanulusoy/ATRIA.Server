using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Handlers;

// "Şirketi kur ve e-postayı gönder": şirket, departmanlar ve kanalları, genel kanal, resmî tatiller, müdür hesabı,
// işlem kaydı ve müdüre giden e-posta TEK işlemde. E-posta gönderilemezse hiçbiri kaydedilmez.
// Kararlar: proje notları, "Uygulama sahibi O1 kararları (19 Aralık 2026)".
//
// ŞİRKET FİLTRESİ: uygulama sahibinin token'ında şirket yok (CurrentCompanyId null), şirket filtreli tablolardan
// okuma hiçbir şey döndürmez. Bu yüzden burada filtreli tablodan HİÇ okunmaz; yeni kayıtların CompanyId'si açıkça verilir
// (ekleme filtreden etkilenmez). Departman ve tatil handler'ları da bu yüzden çağrılmaz, kayıtlar burada eklenir.
public class CreateCompanyCommandHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IRepository<Department> departmentRepository,
    IRepository<Conversation> conversationRepository,
    IRepository<CompanyHoliday> holidayRepository,
    IAuditLog auditLog,
    IEmailService emailService,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateCompanyCommand, BaseResult<CreatedCompanyResult>>
{
    private const int TrialDays = 30;
    private const string ManagerTitle = "Müdür";   // Unvan zorunlu; müdür sonradan İş bilgileri'nden değiştirebilir
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<CreatedCompanyResult>> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        // 1) Müdürün e-postası bütün Atria'da tek olmalı (Identity: RequireUniqueEmail). AppUser şirket filtreli değil.
        string managerEmail = request.ManagerEmail.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(managerEmail) is not null)
        {
            return BaseResult<CreatedCompanyResult>.Fail(
                nameof(request.ManagerEmail), "Bu e-posta adresi başka bir hesapta kullanılıyor.", ErrorType.Conflict);
        }

        // 2) Şirket kodu: boşta olan ilk rastgele kod
        string? code = await CompanyCodeGenerator.FindAvailableAsync(request.Name.Trim(), companyRepository);
        if (code is null)
        {
            return BaseResult<CreatedCompanyResult>.Fail("Şirket kodu üretilemedi. Lütfen tekrar deneyin.");
        }

        // 3) Kayıtlar (henüz kaydedilmedi; aşağıdaki işlemde birlikte yazılır)
        DateOnly today = AppTimeZone.TodayInTurkey();
        Company company = BuildCompany(request, code, today);
        companyRepository.Add(company);

        List<Department> departments = AddDepartments(company.Id, request.Departments);
        AddChannels(company.Id, departments);
        List<int> holidayYears = AddPublicHolidays(company.Id, today);

        // 4) Müdür: yeni şirketin ilk kullanıcısı, kullanıcı adında çakışma olamaz (sayı eklenmez)
        string loginName = LoginNameGenerator.CreateBase(request.ManagerFirstName.Trim(), request.ManagerLastName.Trim());
        string temporaryPassword = TemporaryPasswordGenerator.Create();
        AppUser manager = BuildManager(request, company, code, loginName, managerEmail);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // İşlem kaydı yeni şirketin içine yazılır; işlemi yapan "Atria" görünür (uygulama sahibinin adı, IP'si yazılmaz)
            await auditLog.AddAsync(BuildAuditEntry(company, manager, departments, holidayYears), cancellationToken);

            // CreateAsync: şifreyi kurallara göre kontrol eder, hash'ler ve KAYDEDER. Aynı DbContext'in SaveChanges'i olduğu için
            // şirket, departmanlar, kanallar, tatiller, profil ve işlem kaydı da bu kayıtla yazılır.
            (await userManager.CreateAsync(manager, temporaryPassword)).EnsureSucceeded();
            (await userManager.AddToRoleAsync(manager, RoleNames.Manager)).EnsureSucceeded();

            // SON İŞ: e-posta ("Atria hesabınız hazır"). Gönderilemezse exception -> commit yapılmaz -> şirket kurulmamış olur.
            var email = new LoginCredentialsEmail(
                ToEmail: managerEmail,
                FullName: manager.FullName,
                CompanyName: company.Name,
                CompanyCode: company.Code,
                LoginName: loginName,
                TemporaryPassword: temporaryPassword);

            await emailService.SendAccountCreatedAsync(email, cancellationToken);
        }, cancellationToken);

        return BaseResult<CreatedCompanyResult>.Success(new CreatedCompanyResult(
            company.Id,
            company.Code,
            loginName,
            managerEmail,
            company.Plan,
            company.SubscriptionEndDate,
            departments.Count,
            holidayYears));
    }

    // Formdan gelenler + varsayılanlar (izin, rapor, toplantı ayarları Company'deki varsayılanlarla başlar)
    private static Company BuildCompany(CreateCompanyCommand request, string code, DateOnly today)
    {
        var company = new Company
        {
            Name = request.Name.Trim(),
            Code = code,
            Sector = request.Sector.Trim(),
            TaxOffice = request.TaxOffice.Trim(),
            TaxNumber = request.TaxNumber,
            Phone = request.Phone,
            Email = request.Email.Trim().ToLowerInvariant(),
            Address = request.Address.Trim(),
            WorkStartTime = request.WorkStartTime,
            WorkEndTime = request.WorkEndTime,
            WorkDays = request.WorkDays,
            Plan = request.Plan,
            Status = CompanyStatus.Setup,   // Müdür ilk girişini tamamlayınca (şifresini belirleyince) Aktif olur
            UserLimit = request.UserLimit,
            SubscriptionEndDate = request.Plan == SubscriptionPlan.Trial
                ? today.AddDays(TrialDays)
                : request.SubscriptionEndDate!.Value
        };

        // Varsayılan öğle arası (12:00-13:00) mesainin dışında kalıyorsa öğle arası yok (Şirket bilgileri'nin kuralı)
        if (company.LunchStartTime < company.WorkStartTime || company.LunchEndTime > company.WorkEndTime)
        {
            company.LunchStartTime = null;
            company.LunchEndTime = null;
        }

        return company;
    }

    private List<Department> AddDepartments(Guid companyId, IReadOnlyList<NewCompanyDepartment> rows)
    {
        var departments = new List<Department>();
        foreach (NewCompanyDepartment row in rows.OrderBy(r => r.Floor))
        {
            var department = new Department
            {
                CompanyId = companyId,
                Floor = row.Floor,
                Name = row.Name.Trim(),
                Capacity = row.Capacity
            };

            departmentRepository.Add(department);
            departments.Add(department);
        }

        return departments;
    }

    // Genel duyuru kanalı + her departmanın kanalı (seed ve "Departman ekle" ile aynı adlar)
    private void AddChannels(Guid companyId, List<Department> departments)
    {
        conversationRepository.Add(new Conversation
        {
            CompanyId = companyId,
            Type = ConversationType.CompanyChannel,
            Name = ChannelNames.General,
            Description = ChannelNames.GeneralDescription
        });

        foreach (Department department in departments)
        {
            conversationRepository.Add(new Conversation
            {
                CompanyId = companyId,
                Type = ConversationType.DepartmentChannel,
                DepartmentId = department.Id,
                Name = ChannelNames.ForDepartment(department.Name),
                Description = ChannelNames.DescriptionForDepartment(department.Name)
            });
        }
    }

    // Bu yılın sabit resmî tatilleri; Aralık'ta kuruluyorsa gelecek yılınkiler de
    // (1 Aralık işi bu şirketi o yıl için kaçırmış olur). Dini bayramlar her yıl İK'nın eklediği gibi kalır.
    private List<int> AddPublicHolidays(Guid companyId, DateOnly today)
    {
        var years = new List<int> { today.Year };
        if (today.Month == 12)
        {
            years.Add(today.Year + 1);
        }

        foreach (int year in years)
        {
            foreach (var fixedHoliday in TurkeyPublicHolidays.Fixed)
            {
                holidayRepository.Add(new CompanyHoliday
                {
                    CompanyId = companyId,
                    Date = new DateOnly(year, fixedHoliday.Month, fixedHoliday.Day),
                    Name = fixedHoliday.Name,
                    IsHalfDay = fixedHoliday.IsHalfDay
                });
            }
        }

        return years;
    }

    // Departmanı yok (müdür bütün şirketin). KVKK'yı ilk girişte onaylar, sonra şifresini belirler.
    private static AppUser BuildManager(CreateCompanyCommand request, Company company, string code, string loginName, string managerEmail)
    {
        return new AppUser
        {
            UserName = $"{code}:{loginName}",
            LoginName = loginName,
            Email = managerEmail,
            FirstName = request.ManagerFirstName.Trim(),
            LastName = request.ManagerLastName.Trim(),
            Title = ManagerTitle,
            PhoneNumber = request.ManagerPhone,
            CompanyId = company.Id,
            Status = AccountStatus.PendingFirstLogin,
            Profile = new EmployeeProfile
            {
                CompanyId = company.Id,
                AnnualLeaveDays = company.DefaultAnnualLeaveDays
            }
        };
    }

    private static AuditEntry BuildAuditEntry(Company company, AppUser manager, List<Department> departments, List<int> holidayYears)
    {
        string departmentList = string.Join(", ", departments.Select(d => $"Kat {d.Floor} {d.Name} ({d.Capacity} kişi)"));
        string workHours = company.WorkStartTime.ToString("HH:mm", CultureInfo.InvariantCulture) + "-"
            + company.WorkEndTime.ToString("HH:mm", CultureInfo.InvariantCulture);

        var details = new List<AuditLogDetail>
        {
            new() { Label = "Şirket kodu", Value = company.Code },
            new() { Label = "Müdür", Value = manager.FullName },
            new() { Label = "Müdür kullanıcı adı", Value = manager.LoginName! },
            new() { Label = "Departmanlar", Value = departmentList },
            new() { Label = "Mesai", Value = workHours },
            new() { Label = "Paket", Value = DisplayNames.ForSubscriptionPlan(company.Plan) },
            new() { Label = "Kişi sınırı", Value = company.UserLimit.ToString(Turkish) },
            new() { Label = "Abonelik bitişi", Value = company.SubscriptionEndDate.ToString("d MMMM yyyy", Turkish) },
            new() { Label = "Resmî tatiller", Value = string.Join(", ", holidayYears) }
        };

        return new AuditEntry
        {
            Event = AuditEvents.CompanyCreated,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = company.Name,
            TargetDetail = company.Code,
            Summary = $"Müdür {manager.FullName}, {departments.Count} departman",
            Details = details,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        };
    }
}