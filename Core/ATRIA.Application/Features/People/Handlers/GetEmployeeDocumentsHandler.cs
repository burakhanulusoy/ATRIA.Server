using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

// İK'nın kişi sayfasındaki Özlük dosyası. Liste EmployeeDocumentsReader'da (Profilim de aynısını kullanır).
public class GetEmployeeDocumentsHandler(
    UserManager<AppUser> userManager,
    EmployeeDocumentsReader documentsReader,
    ICurrentUserService currentUser) : IRequestHandler<GetEmployeeDocumentsQuery, BaseResult<EmployeeDocumentsResult>>
{
    public async Task<BaseResult<EmployeeDocumentsResult>> Handle(GetEmployeeDocumentsQuery request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<EmployeeDocumentsResult>.NotFound("Kişi bulunamadı.");
        }

        EmployeeDocumentsResult result = await documentsReader.ReadAsync(user.Id);
        return BaseResult<EmployeeDocumentsResult>.Success(result);
    }
}