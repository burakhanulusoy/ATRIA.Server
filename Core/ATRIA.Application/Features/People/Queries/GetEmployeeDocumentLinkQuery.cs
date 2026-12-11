using ATRIA.Application.Base;
using ATRIA.Application.Features.People.Results;
using MediatR;

namespace ATRIA.Application.Features.People.Queries;

// Belgeyi açmak için 5 dakikalık bağlantı. Angular, "Görüntüle" tıklanınca bunu ister ve yeni sekmede açar.
public record GetEmployeeDocumentLinkQuery(Guid UserId, Guid DocumentId) : IRequest<BaseResult<DocumentLinkResult>>;