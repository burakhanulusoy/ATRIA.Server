using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Companies.Results;

// Şirket kuruldu. Geçici şifre BURADA YOK: sadece müdürün e-postasında (uygulama sahibi de görmez).
public record CreatedCompanyResult(
    Guid CompanyId,
    string CompanyCode,
    string ManagerLoginName,
    string ManagerEmail,
    SubscriptionPlan Plan,
    DateOnly SubscriptionEndDate,
    int DepartmentCount,
    IReadOnlyList<int> HolidayYears);