namespace ATRIA.Application.Constants;

// Token'a (JWT) bizim eklediğimiz özel bilgilerin (claim) adları.
// Kullanıcı Id'si ve rol için .NET'in hazır adlarını kullanıyoruz (ClaimTypes.NameIdentifier, ClaimTypes.Role);
// şirket Id'si için hazır bir ad olmadığından kendimiz tanımlıyoruz.
// Token'ı yazan (JwtService) ve okuyan (CurrentUserService) AYNI sabiti kullanır; yazım farkı olamaz.
public static class ClaimNames
{
    public const string CompanyId = "companyId";
}