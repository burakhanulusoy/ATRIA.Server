using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Sadece isteğe bağlı belgeler silinebilir (CV, sertifika...). Zorunlu belgeler sadece değiştirilir.
public record DeleteEmployeeDocumentCommand(Guid UserId, Guid DocumentId) : IRequest<BaseResult<bool>>;