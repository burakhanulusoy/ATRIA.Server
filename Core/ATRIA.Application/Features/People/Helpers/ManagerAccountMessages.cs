namespace ATRIA.Application.Features.People.Helpers;

// Müdür hesabının İK'ya kapalı işlemleri. Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public static class ManagerAccountMessages
{
    public const string PasswordByPlatform = "Müdürün geçici şifresini Atria gönderir. Müdürün giriş ekranındaki destek formunu doldurması gerekir.";
    public const string ContactLocked = "Müdür hesabını güvenliğe aldı. Hesap açılana kadar telefonu ve e-postası değiştirilemez.";
}