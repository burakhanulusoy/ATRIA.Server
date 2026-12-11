using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

// Kişisel bilgiler sayfasını doldurmak için. Taslağa geri dönüldüğünde ya da düzenlemede kullanılır.
public record GetPersonalInfoQuery(Guid Id) : IRequest<BaseResult<PersonalInfoResult>>;