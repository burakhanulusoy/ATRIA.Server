using ATRIA.Application.Base;
using ATRIA.Application.Features.Office.Results;
using MediatR;

namespace ATRIA.Application.Features.Office.Queries;

// Ofis görünümünün bütün verisi: bütün katlar (herkes bütün katları görebilir).
public record GetOfficeQuery : IRequest<BaseResult<OfficeResult>>;