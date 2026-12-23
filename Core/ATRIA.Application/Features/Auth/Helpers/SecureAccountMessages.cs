namespace ATRIA.Application.Features.Auth.Helpers;

// "Bu işlemi ben yapmadım" (Profilim P8) mesajları ("siz" dili, giriş tarafı ekranları).
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public static class SecureAccountMessages
{
    // Süresi dolan, kullanılmış, iptal edilmiş ya da hiç olmayan bilet: hepsi aynı mesaj
    public const string LinkInvalid = "Bu bağlantı artık geçerli değil. Bağlantılar 7 gün geçerlidir ve bir kez kullanılabilir. Hesabınızla ilgili bir sorun varsa şirketinizin İK birimine, müdürseniz Atria desteğe yazın.";
    // Kayıttaki "Kaynak e-posta" satırının etiketi: İK'nın kişi sayfasındaki bant (P8b) bu satırı okur
    public const string SourceDetailLabel = "Kaynak e-posta";

    // Giriş ekranı: sadece şifre doğru girildiğinde gösterilir
    public const string LoginClosed = "Hesabınız güvenliğe alındı. Giriş ve şifre sıfırlama şu an kapalı. Hesabınızı açmak için şirketinizin İK birimine başvurun.";


    // Müdürün hesabını İK değil uygulama sahibi açar; yanında "Destek formunu aç" bağlantısı görünür
    public const string ManagerLoginClosed = "Hesabınız güvenliğe alındı. Giriş ve şifre sıfırlama şu an kapalı. Müdür hesaplarını Atria açar. Destek formunu doldurun, sizinle iletişime geçelim.";

    public static string LoginClosedFor(bool isManager)
    {
        return isManager ? ManagerLoginClosed : LoginClosed;
    }


}