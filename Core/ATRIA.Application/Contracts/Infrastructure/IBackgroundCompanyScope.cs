namespace ATRIA.Application.Contracts.Infrastructure;

// Token'sız çalışan kodun (Hangfire işleri, LiveKit webhook'u) "şu an bu şirket için çalışıyorum" demesi.//
// Neden gerekli? Arka plan işinde HTTP isteği ve token yok; ICurrentUserService.CompanyId boş gelir ve şirket filtresi
// HİÇBİR ŞEY döndürmez. İş, her şirket için ayrı bir DI kapsamı açar ve Enter(companyId) der; o kapsamda
// CompanyId bu şirket olur, filtre her zamanki gibi çalışır (sadece o şirketin verisi).
// Böylece var olan handler'lar arka planda da AYNEN kullanılır (örnek: PublicHolidayJob, İK'nın tatil düğmesinin komutunu çalıştırır).
// Kullanımı: scopeFactory.RunForCompanyAsync(...) (Application/Extensions/CompanyScopeExtensions.cs).
//
// Webhook'ta kapsam, imza doğrulandıktan ve toplantının şirketi bulunduktan sonra aynı istek içinde açılır.
// GÜVENLİK: Bu değer SADECE token yokken okunur. Giriş yapmış kullanıcının isteğinde her zaman token'daki şirket geçerlidir.
public interface IBackgroundCompanyScope
{
    void Enter(Guid companyId);
}