using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

// Kişinin GÜNCEL belgeleri + zorunlu belge özeti ("6 belgeden 4'ü yüklendi, 2 belge eksik").
public record GetEmployeeDocumentsQuery(Guid UserId) : IRequest<BaseResult<EmployeeDocumentsResult>>;