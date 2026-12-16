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
    TimeOnly? LunchStartTime,       // Öğle arası; ikisi de boşsa öğle arası yok
    TimeOnly? LunchEndTime,
    int DefaultAnnualLeaveDays,
    bool AutoAddPublicHolidays,
    int MeetingCapacity) : IRequest<BaseResult<bool>>;