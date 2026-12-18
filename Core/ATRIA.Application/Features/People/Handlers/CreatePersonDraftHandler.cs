using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class CreatePersonDraftHandler(
    UserManager<AppUser> userManager,
    IRepository<EmployeeProfile> profileRepository,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    IUserReadService userReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CreatePersonDraftCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(CreatePersonDraftCommand request, CancellationToken cancellationToken)
    {
        // 1) İşlemi yapanın şirketi. Kişi HER ZAMAN bu şirkete eklenir; istekten şirket bilgisi alınmaz.
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<Guid>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // 2) Komutu iki varlığa böl (boşluklar temizlenir, "" -> null; PeopleProfile'daki ValueTransformer)
        AppUser user = mapper.Map<AppUser>(request);
        EmployeeProfile profile = mapper.Map<EmployeeProfile>(request);

        // 3) E-posta bütün sistemde tek olmalı (Identity: RequireUniqueEmail).
        // Identity de kontrol ediyor ama burada kontrol edersek kullanıcıya açık bir mesaj ve 409 dönebiliriz.
        if (await userManager.FindByEmailAsync(user.Email!) is not null)
        {
            return BaseResult<Guid>.Conflict("Bu e-posta adresi başka bir hesapta kullanılıyor.");
        }


        // 3b) Cep telefonu şirkette tek hesapta olmalı: doğrulama kodu yanlış kişiye gitmesin. Taslakta telefon isteğe bağlı.
        if (user.PhoneNumber is not null &&
            await userReadService.IsPhoneNumberTakenAsync(companyId.Value, user.PhoneNumber, null, cancellationToken))
        {
            return BaseResult<Guid>.Fail(nameof(user.PhoneNumber), PhoneNumberMessages.Taken, ErrorType.Conflict);
        }

        // 4) Kimlik no şirket içinde tek olmalı. Şirket filtresi sayesinde sadece BU şirketin profillerine bakılır.
        if (profile.NationalId is not null &&
              await profileRepository.AnyAsync(p => p.NationalId == profile.NationalId))
        {
            return BaseResult<Guid>.Conflict("Bu T.C. kimlik numarasıyla kayıtlı bir kişi zaten var.");
        }

        // 5) Yıllık izin günü şirketin varsayılanıyla başlar (Şirket bilgileri: 30 gün). İş bilgileri sayfasında değiştirilebilir.
        Company? company = await companyRepository.GetByIdAsync(companyId.Value);
        if (company is null)
        {
            return BaseResult<Guid>.NotFound("Şirket bulunamadı.");
        }

        // 6) Taslak kullanıcı.
        // UserName: Identity boş kullanıcı adına izin vermez. Gerçek kullanıcı adı (ABC-4821:onur.demirtas)
        // hesap açılırken üretilecek. O zamana kadar benzersiz ve giriş yapılamayan bir ad veriyoruz.
        // LoginName null: henüz kullanıcı adı yok. Status: varsayılan Draft (AppUser'da).
        user.CompanyId = companyId;
        user.UserName = $"draft:{user.Id}";

        profile.CompanyId = companyId.Value;
        profile.AnnualLeaveDays = company.DefaultAnnualLeaveDays;

        // 7) Profili kullanıcıya bağla. TEK kayıt işleminde ikisi birlikte yazılır:
        // CreateAsync kullanıcıyı eklerken bağlı profili de ekler, UserId'yi EF Core kendisi doldurur.
        // İkisi aynı SaveChanges'te olduğu için ya ikisi de kaydedilir ya hiçbiri (transaction gerekmez).
        user.Profile = profile;


        // İşlem kaydı: CreateAsync aynı DbContext'in SaveChanges'ini çağırır, kayıt taslakla birlikte yazılır.
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.DraftCreated,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = "Taslak"
        }, cancellationToken);

        // ŞİFRESİZ oluşturma: taslağın şifresi yok, giriş yapamaz. Geçici şifre hesap açılırken üretilecek.
        IdentityResult result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            return BaseResult<Guid>.Fail(result.Errors);
        }

        return BaseResult<Guid>.Success(user.Id);
    }
}