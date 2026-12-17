using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Auth.Models;

// LoginCommandHandler'ın işlem kaydına verdiği başarısız giriş bilgisi.
public class LoginFailure
{
    public required string Reason { get; init; }   // LoginFailureReasons'tan

    // Denenen hesap biliniyorsa. Bilinmiyorsa kayıt şirketsiz yazılır, hedef "Bilinmeyen kullanıcı" olur.
    public AppUser? User { get; init; }

    // Hesabın şirketi (kilit e-postasındaki şirket adı için). Uygulama sahibinin şirketi yok.
    public Company? Company { get; init; }

    // Bu hatalı denemeyle hesap kilitlendi mi (5. hatalı deneme)
    public bool LockedNow { get; init; }
}