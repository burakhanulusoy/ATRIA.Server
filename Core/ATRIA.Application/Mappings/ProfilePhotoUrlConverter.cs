using ATRIA.Application.Contracts.Infrastructure;
using AutoMapper;

namespace ATRIA.Application.Mappings;

// AutoMapper dönüştürücüsü: veritabanındaki fotoğraf YOLUNU imzalı ADRESE çevirir.
// Fotoğraf gösteren her sonuçta (departman üyeleri, kişiler listesi, profil...) aynı satırla kullanılır:
//   .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath))
//
// IImageStorage'ı constructor'dan alabiliyor çünkü AddAutoMapper dönüştürücüleri DI ile oluşturur.
public class ProfilePhotoUrlConverter(IImageStorage imageStorage) : IValueConverter<string?, string?>
{
    public string? Convert(string? sourceMember, ResolutionContext context)
    {
        return imageStorage.GetProfilePhotoUrl(sourceMember);
    }
}