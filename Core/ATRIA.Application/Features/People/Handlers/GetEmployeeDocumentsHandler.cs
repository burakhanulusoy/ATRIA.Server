using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class GetEmployeeDocumentsHandler(
    UserManager<AppUser> userManager,
    IRepository<EmployeeDocument> documentRepository,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetEmployeeDocumentsQuery, BaseResult<EmployeeDocumentsResult>>
{
    public async Task<BaseResult<EmployeeDocumentsResult>> Handle(GetEmployeeDocumentsQuery request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<EmployeeDocumentsResult>.NotFound("Kişi bulunamadı.");
        }

        // Sadece GÜNCEL belgeler; yükleyen kişi de yüklenir (Eager loading: "Gül Kara yükledi")
        var documents = await documentRepository.GetWhereAsync(
            d => d.UserId == user.Id && d.IsCurrent,
            d => d.UploadedBy);

        // Ekrandaki sıra: türe göre (enum sırası tasarımdaki sırayla aynı), aynı türde eskiden yeniye
        List<EmployeeDocumentResult> items = mapper.Map<List<EmployeeDocumentResult>>(
            documents.OrderBy(d => d.Type).ThenBy(d => d.CreatedAt).ToList());

        // Zorunlu belge özeti
        List<DocumentType> missing = DocumentTypeRules.RequiredTypes
            .Where(type => !items.Any(d => d.Type == type))
            .ToList();

        var result = new EmployeeDocumentsResult
        {
            RequiredCount = DocumentTypeRules.RequiredTypes.Count(),
            UploadedRequiredCount = DocumentTypeRules.RequiredTypes.Count() - missing.Count,
            MissingRequiredTypes = missing,
            Documents = items
        };

        return BaseResult<EmployeeDocumentsResult>.Success(result);
    }
}