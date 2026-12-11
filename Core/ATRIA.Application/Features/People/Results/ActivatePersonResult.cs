namespace ATRIA.Application.Features.People.Results;

// Angular başarı mesajında gösterir: "Hesap açıldı. Giriş bilgileri onur.demirtas@... adresine gönderildi."
// Geçici şifre BURADA YOK: İK dahil kimse görmez, sadece kişinin e-postasına gider.
public record ActivatePersonResult(Guid Id, string LoginName, string Email);