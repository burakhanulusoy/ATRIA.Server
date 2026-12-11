namespace ATRIA.Application.Features.People.Results;

// ExpiresAt: Angular bağlantıyı saklamaz; her açılışta yenisini ister. Bilgi amaçlı döner.
public record DocumentLinkResult(string Url, DateTime ExpiresAt);