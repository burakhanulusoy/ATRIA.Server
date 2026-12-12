using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Commands;

// İK'nın kaydetmesi: SADECE izin ayarları. Diğer alanlar bu komutta yok; İK onları değiştiremez.
public record UpdateLeaveSettingsCommand(
    int DefaultAnnualLeaveDays,
    bool AutoAddPublicHolidays,
    int ExcuseLeaveDaysPerYear) : IRequest<BaseResult<bool>>;   // Mazeret izni yıllık üst sınırı