using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.People;

public class PeopleProfile : Profile
{
    public PeopleProfile()
    {
        // TEMİZLİK: Bu profildeki BÜTÜN string alanlara uygulanır (sadece bu profil, diğer profiller etkilenmez).
        // Baştaki ve sondaki boşluklar silinir; boş metin ("") null olur.
        // Neden önemli? Angular boş alanı "" gönderebilir. İki kişinin kimlik no'su "" olursa veritabanındaki
        // "aynı şirkette aynı kimlik no olamaz" kuralına takılır (o kural sadece NULL'ları hariç tutuyor).
        ValueTransformers.Add<string?>(value => string.IsNullOrWhiteSpace(value) ? null : value.Trim());

        // ---------- OLUŞTURMA: komut iki varlığa bölünür ----------
        // Ad, soyad, e-posta, telefon -> AppUser.  Kimlik no, doğum tarihi, adres, acil kişi -> EmployeeProfile.
        // AutoMapper adı aynı olan alanları eşler; diğer tarafta karşılığı olmayan alanlara dokunmaz.
        CreateMap<CreatePersonDraftCommand, AppUser>();
        CreateMap<CreatePersonDraftCommand, EmployeeProfile>();

        // ---------- GÜNCELLEME ----------
        // Id YOKSAYILIR: komuttaki Id kullanıcının Id'si. Profile eşlenirse profilin kendi Id'sinin üstüne yazılır
        // ve EF Core "anahtar değiştirilemez" hatası verir. Kullanıcıda da yoksayıyoruz; zaten aynı değer, değişmemeli.
        CreateMap<UpdatePersonalInfoCommand, AppUser>()
            .ForMember(d => d.Id, o => o.Ignore());
        CreateMap<UpdatePersonalInfoCommand, EmployeeProfile>()
            .ForMember(d => d.Id, o => o.Ignore());

        // ---------- OKUMA: iki varlık tek sonuçta birleşir ----------
        CreateMap<AppUser, PersonalInfoResult>()
            .ForMember(d => d.Secured, o => o.Ignore())                                         // Handler işlem kaydından doldurur (P8)
            .ForMember(d => d.LastSavedAt, o => o.MapFrom(s => s.UpdatedAt ?? s.CreatedAt))   // Hiç güncellenmediyse oluşturma zamanı
                        .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        // Profilin Id'si sonucun Id'sinin (kullanıcı Id'si) üstüne yazılmasın
        CreateMap<EmployeeProfile, PersonalInfoResult>()
     .ForMember(d => d.Id, o => o.Ignore())
     .ForMember(d => d.Secured, o => o.Ignore());


        // ---------- İŞ BİLGİLERİ ----------
        // Komut -> AppUser: DepartmentId, Title. Komut -> EmployeeProfile: StartDate, WorkType, ContractType,
        // ContractEndDate, AnnualLeaveDays. Role iki tarafta da yok, kendiliğinden atlanır.
        CreateMap<UpdateWorkInfoCommand, AppUser>()
            .ForMember(d => d.Id, o => o.Ignore());
        CreateMap<UpdateWorkInfoCommand, EmployeeProfile>()
            .ForMember(d => d.Id, o => o.Ignore());

        // Okuma: DepartmentName, Role ve AssignableRoles handler'da doldurulur
        CreateMap<AppUser, WorkInfoResult>();
        CreateMap<EmployeeProfile, WorkInfoResult>()
            .ForMember(d => d.Id, o => o.Ignore());

        // ---------- BELGELER ----------
        CreateMap<EmployeeDocument, EmployeeDocumentResult>()
            .ForMember(d => d.UploadedAt, o => o.MapFrom(s => s.CreatedAt))
            .ForMember(d => d.UploadedByName, o => o.MapFrom(s => s.UploadedBy.FullName))   // UploadedBy handler'da Include edildi
            .ForMember(d => d.IsRequired, o => o.MapFrom(s => DocumentTypeRules.IsRequired(s.Type)))
            .ForMember(d => d.IsSpecialCategory, o => o.MapFrom(s => DocumentTypeRules.IsSpecialCategory(s.Type)));





        // ---------- KİŞİLER LİSTESİ ----------
        CreateMap<PersonListRow, PersonListItemResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath))
            .ForMember(d => d.RequiredDocumentCount, o => o.MapFrom(s => DocumentTypeRules.RequiredTypes.Count()))
            // DayNumber: tarihin "kaçıncı gün" karşılığı; farkı gün sayısını verir. Rapor yoksa null.
            .ForMember(d => d.HealthReportDaysLeft, o => o.MapFrom(s => s.HealthReportExpiresOn.HasValue
                ? s.HealthReportExpiresOn.Value.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber
                : (int?)null));





    }
}