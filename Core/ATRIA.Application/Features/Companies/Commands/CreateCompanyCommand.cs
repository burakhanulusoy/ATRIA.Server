using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies: uygulama sahibi yeni şirketi kurar ve müdür hesabını açar ("Yeni şirket kur" ekranı).
// Kararlar: proje notları, "Uygulama sahibi O1 kararları (19 Aralık 2026)".
// Telefonlar +90 ile gelir (Angular "0212 555 61 30" yazımını "+902125556130" yapar). Logo bu adımda yok.
// SubscriptionEndDate: Deneme paketinde boş bırakılır (bugün + 30 gün otomatik); diğer paketlerde zorunlu.
public record CreateCompanyCommand(
    string Name,
    string Sector,
    string TaxOffice,
    string TaxNumber,
    string Phone,
    string Email,
    string Address,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    WorkDays WorkDays,
    IReadOnlyList<NewCompanyDepartment> Departments,
    string ManagerFirstName,
    string ManagerLastName,
    string ManagerEmail,
    string ManagerPhone,
    SubscriptionPlan Plan,
    int UserLimit,
    DateOnly? SubscriptionEndDate) : IRequest<BaseResult<CreatedCompanyResult>>, ICompanyIdentity;

// Formdaki bir departman satırı: "Kat 3 | Muhasebe | 8 kişi"
public record NewCompanyDepartment(int Floor, string Name, int Capacity);