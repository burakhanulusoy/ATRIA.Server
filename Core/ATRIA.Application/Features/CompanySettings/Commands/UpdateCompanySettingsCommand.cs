using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Commands;

// Müdürün "Değişiklikleri kaydet" düğmesi: değiştirilebilir BÜTÜN bölümler (logo hariç, o ayrı yüklenir).
public record UpdateCompanySettingsCommand(
    string Phone,
    string Email,
    string Address,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    WorkDays WorkDays,
    int DefaultAnnualLeaveDays,
    bool AutoAddPublicHolidays,
    int MeetingCapacity) : IRequest<BaseResult<bool>>;