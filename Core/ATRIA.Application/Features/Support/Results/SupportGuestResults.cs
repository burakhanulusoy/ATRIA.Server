namespace ATRIA.Application.Features.Support.Results;

// Form gönderildi ekranı: "Numaranız D-2026-000147. Cevabı mu***@kuzeygida.example adresine göndereceğiz."
// Şirket kodunun doğru olup olmadığı BİLEREK söylenmez.
public record SupportGuestCreatedResult(string Number, string MaskedEmail);

// Uygulama sahibinin gördüğü "Kimliği doğrulanmadı" kartı. Hepsi kişinin yazdığı, doğrulanmamış bilgi.
public record SupportGuestResult(
    string Name,
    string Email,
    string? CompanyCode,         // Yazdığı kod; şirket bulunamadıysa ekranda şirket kartı olmaz
    bool? MatchesManagerEmail);  // E-posta o şirketin müdürününkiyle aynı mı? Şirket belli değilse boş