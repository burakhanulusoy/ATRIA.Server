using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Application.Features.CompanySettings.Results;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.CompanySettings;

public class CompanySettingsProfile : Profile
{
    public CompanySettingsProfile()
    {
        // Okuma: adı aynı olan alanlar eşlenir. UsedSeats ve yetki alanları handler'da doldurulur.
        CreateMap<Company, CompanySettingsResult>();

        // Güncelleme: komutlarda Id yok; sadece komuttaki alanlar şirkete yazılır
        CreateMap<UpdateCompanySettingsCommand, Company>();
        CreateMap<UpdateLeaveSettingsCommand, Company>();
        CreateMap<UpdateReportSettingsCommand, Company>();
    }
}