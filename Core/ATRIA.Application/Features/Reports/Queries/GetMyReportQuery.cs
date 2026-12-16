using ATRIA.Application.Base;
using ATRIA.Application.Features.Reports.Results;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Raporum: giriş yapan kişinin dönem raporu. Tarihler boşsa bu ay (ayın 1'inden bugüne).
public record GetMyReportQuery(DateOnly? From, DateOnly? To) : IRequest<BaseResult<PersonalReportResult>>;