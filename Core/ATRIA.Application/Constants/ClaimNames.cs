namespace ATRIA.Application.Constants;

// Token'a (JWT) bizim eklediğimiz özel bilgilerin (claim) adları.
// Kullanıcı Id'si ve rol için .NET'in hazır adlarını kullanıyoruz (ClaimTypes.NameIdentifier, ClaimTypes.Role);
// şirket Id'si için hazır bir ad olmadığından kendimiz tanımlıyoruz.
// Token'ı yazan (JwtService) ve okuyan (CurrentUserService) AYNI sabiti kullanır; yazım farkı olamaz.
public static class ClaimNames
{
    public const string CompanyId = "companyId";



    // YENİ: İlk giriş adımları (KVKK onayı, şifre belirleme) bitmediyse token'a "true" olarak eklenir.
    // Böyle bir token'la sadece ilk giriş endpoint'leri çalışır; diğer her yer 403 döner.
    public const string SetupRequired = "setupRequired";

    // Güvenlik damgasının kısa özeti (SecurityStampFingerprint). Her istekte kişinin güncel damgasıyla karşılaştırılır;
    // şifre değişince, sıfırlanınca ya da hesap kapanınca eski token'lar hemen düşer (Profilim P5).
    public const string SecurityStamp = "sstamp";




}






