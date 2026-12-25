using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class UpdatePersonalInfoHandler(
    UserManager<AppUser> userManager,
    IUserReadService userReadService,
    IRepository<EmployeeProfile> profileRepository,
    IAuditLog auditLog, AuditPersonDescriber personDescriber,
    PersonContactChangeService contactChangeService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<UpdatePersonalInfoCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdatePersonalInfoCommand request, CancellationToken cancellationToken)
    {
        // 1) Kişiyi bul. AppUser'da şirket filtresi YOK, bu yüzden şirketi elle kontrol ediyoruz.
        // Başka şirketin kişisiyse "bulunamadı" diyoruz: o kişinin var olduğunu bile söylemiyoruz.
        AppUser? user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<bool>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<bool>.Conflict("Kapatılmış bir hesabın bilgileri değiştirilemez.");
        }

        // 2) Profil (şirket filtresi burada otomatik çalışır). Takip edilen (tracked) nesne döner.
        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            return BaseResult<bool>.NotFound("Kişinin özlük bilgileri bulunamadı.");
        }

        // 3) Değişikliklerden ÖNCEKİ e-postayı ve telefonu sakla, sonra yeni değerleri mevcut nesnelerin üstüne yaz
        string? previousEmail = user.Email;
        string? previousPhoneNumber = user.PhoneNumber;
        PersonalInfoSnapshot before = PersonalInfoSnapshot.Take(user, profile);
        mapper.Map(request, user);
        mapper.Map(request, profile);

        // 3b) Hesabını güvenliğe alan müdürün telefonu ve e-postası kilitli; doğrusunu uygulama sahibi yazar
        bool contactChanged = user.PhoneNumber != previousPhoneNumber
            || !string.Equals(previousEmail, user.Email, StringComparison.OrdinalIgnoreCase);
        if (user.SecuredAt is not null && contactChanged && await userManager.IsInRoleAsync(user, RoleNames.Manager))
        {
            return BaseResult<bool>.Conflict(ManagerAccountMessages.ContactLocked);
        }


        // 4) E-posta değiştiyse yenisi başkasında olmamalı
        if (!string.Equals(previousEmail, user.Email, StringComparison.OrdinalIgnoreCase) &&
            await userManager.FindByEmailAsync(user.Email!) is not null)
        {
            return BaseResult<bool>.Conflict("Bu e-posta adresi başka bir hesapta kullanılıyor.");
        }

        // 4b) Açılmış hesapta (ilk giriş bekleyen ya da aktif) cep telefonu zorunlu: doğrulama kodları buraya gider.
        // Taslakta isteğe bağlı; hesap açılırken ActivatePersonHandler ister.
        if (user.Status != AccountStatus.Draft && user.PhoneNumber is null)
        {
            return BaseResult<bool>.Fail(nameof(user.PhoneNumber), PhoneNumberMessages.Required);
        }

        // 4c) Telefon değiştiyse yenisi şirkette başka bir hesapta olmamalı
        if (user.PhoneNumber is not null && user.PhoneNumber != previousPhoneNumber &&
            await userReadService.IsPhoneNumberTakenAsync(user.CompanyId!.Value, user.PhoneNumber, user.Id, cancellationToken))
        {
            return BaseResult<bool>.Fail(nameof(user.PhoneNumber), PhoneNumberMessages.Taken, ErrorType.Conflict);
        }

        // 5) Kimlik no başka bir kişide olmamalı (kendisi hariç)
        if (profile.NationalId is not null &&
            await profileRepository.AnyAsync(p => p.NationalId == profile.NationalId && p.UserId != user.Id))
        {
            return BaseResult<bool>.Conflict("Bu T.C. kimlik numarasıyla kayıtlı bir kişi zaten var.");
        }

        // Açılmış hesapta (ilk giriş bekleyen ya da aktif) telefon ve e-posta güvenlik bilgisidir:
        // ayrı kayda (account.phone_changed, account.email_changed) yazılır, kişiye bilgi e-postası gider.
        // Taslakta diğer kişisel bilgilerle birlikte kalır (proje notları, "Profilim P1b kararları").
        bool isOpenedAccount = user.Status != AccountStatus.Draft;

        // İşlem kaydı (sadece değişen alanlar; KVKK alanlarında değer yazılmaz). Aşağıdaki kayıtla birlikte yazılır.
        var changes = new AuditChangeList();
        before.TrackChangesTo(PersonalInfoSnapshot.Take(user, profile), changes, includeContactFields: !isOpenedAccount);
        if (changes.HasChanges)
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.PersonalInfoChanged,
                TargetType = AuditTargetType.Person,
                TargetId = user.Id,
                TargetName = user.FullName,
                TargetDetail = await personDescriber.DescribeAsync(user),
                Summary = changes.BuildSummary(),
                Changes = changes.Items
            }, cancellationToken);
        }

        // Telefon ve e-posta: güvenlik kayıtları eklenir, PhoneChangedAt ve EmailChangedAt dolar (hepsi aşağıdaki kayıtla birlikte)
        ContactChangeNotices contactNotices = isOpenedAccount
                                             ? await contactChangeService.PrepareAsync(user, previousEmail, previousPhoneNumber, cancellationToken)
                                             : ContactChangeNotices.None;

        // 6) Kaydet. UpdateAsync kullanıcıyı doğrular, NormalizedEmail'i günceller ve SaveChanges çağırır.
        // Profil de AYNI DbContext'te takip edildiği için aynı SaveChanges'te kaydedilir: ikisi birlikte kaydedilir ya da hiçbiri.
        IdentityResult result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BaseResult<bool>.Fail(result.Errors);
        }

        // 7) Bilgi e-postaları ve bildirimler kayıttan SONRA: kayıt başarısızsa gitmez
        await contactChangeService.NotifyAsync(user, contactNotices);

        return BaseResult<bool>.Success(true);
    }
}