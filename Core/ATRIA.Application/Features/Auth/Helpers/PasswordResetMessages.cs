namespace ATRIA.Application.Features.Auth.Helpers;

// Şifremi unuttum ekranlarının mesajları ("siz" dili, giriş tarafı ekranları).
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public static class PasswordResetMessages
{
    public const string CodeSent = "Bu bilgilere ait bir hesap varsa kayıtlı telefonunuza 6 haneli bir kod gönderdik.";

    // Yanlış kod, süresi dolan kod, hakkı biten kod ve olmayan hesap: hepsi aynı mesaj (hesap belli edilmez)
    public const string InvalidCode = "Kod hatalı ya da süresi dolmuş. Yeni kod isteyebilirsiniz.";

    public const string TicketExpired = "Şifre sıfırlama süreniz doldu. Lütfen baştan başlayın.";

    public const string SameAsCurrent = "Yeni şifreniz şu anki şifrenizden farklı olmalı.";
}