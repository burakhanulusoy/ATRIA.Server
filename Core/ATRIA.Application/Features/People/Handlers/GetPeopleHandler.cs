using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.People.Handlers;

public class GetPeopleHandler(
    IUserReadService userReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetPeopleQuery, BaseResult<PeoplePageResult>>
{
    private const int DefaultPageSize = 10;   // Tasarımda sayfa başına 10 kişi

    public async Task<BaseResult<PeoplePageResult>> Handle(GetPeopleQuery request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<PeoplePageResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        int page = request.Page ?? 1;
        int pageSize = request.PageSize ?? DefaultPageSize;

        var filter = new PeopleListFilter(request.Search, request.DepartmentId, request.Role, request.Status, request.Secured);
        var (rows, totalCount) = await userReadService.GetPeoplePageAsync(companyId.Value, filter, page, pageSize, cancellationToken);
        int draftCount = await userReadService.CountDraftsAsync(companyId.Value, cancellationToken);

        // Ham satırlar -> ekran satırları (fotoğraf yolu -> imzalı adres, belge sayıları, kalan gün)
        var result = new PeoplePageResult
        {
            Items = mapper.Map<List<PersonListItemResult>>(rows),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            DraftCount = draftCount
        };

        return BaseResult<PeoplePageResult>.Success(result);
    }
}