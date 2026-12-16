using ATRIA.Application.Base;
using ATRIA.Application.Features.Reports.Results;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Şirket raporundaki "Kişisel raporlar, kişi ara": sadece raporu açılabilecek kişiler. Search boşsa ilk kişiler (ada göre).
public record SearchReportPeopleQuery(string? Search) : IRequest<BaseResult<List<ReportPersonOptionResult>>>;