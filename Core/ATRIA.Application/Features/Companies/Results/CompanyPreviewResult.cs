namespace ATRIA.Application.Features.Companies.Results;

// CompanyCodeSample: şu an boşta olan bir örnek ("NOV-8862"). Ayrılmaz; kesin kod şirket kurulurken yeniden üretilir.
// ManagerLoginName: yeni şirkette ilk kullanıcı müdür olduğu için çakışma olmaz, kurulunca da aynısı olur.
public record CompanyPreviewResult(string? CompanyCodeSample, string? ManagerLoginName, int TemporaryPasswordLength);