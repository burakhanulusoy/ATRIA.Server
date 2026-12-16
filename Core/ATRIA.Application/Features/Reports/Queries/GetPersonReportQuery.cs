using ATRIA.Application.Base;
using ATRIA.Application.Features.Reports.Results;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Yöneticinin kişi raporu. Hesap ve dönem kuralları Raporum ile aynı; yetki PersonReportAccess'te.
public record GetPersonReportQuery(Guid UserId, DateOnly? From, DateOnly? To) : IRequest<BaseResult<PersonalReportResult>>;