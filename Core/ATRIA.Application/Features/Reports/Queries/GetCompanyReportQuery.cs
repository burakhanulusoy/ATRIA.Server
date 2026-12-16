using ATRIA.Application.Base;
using ATRIA.Application.Features.Reports.Results;
using MediatR;

namespace ATRIA.Application.Features.Reports.Queries;

// Şirket raporu. DepartmentId boşsa: müdürde bütün şirket, departman yöneticisinde kendi departmanı.
public record GetCompanyReportQuery(DateOnly? From, DateOnly? To, Guid? DepartmentId) : IRequest<BaseResult<CompanyReportResult>>;