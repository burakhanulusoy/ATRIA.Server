using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// Talebe belge ekler; varsa eskisinin yerine geçer. Content: endpoint'in açtığı dosya akışı.
public record UploadLeaveDocumentCommand(
    Guid LeaveRequestId,
    Stream Content,
    string FileName,
    string ContentType,
    long SizeInBytes) : IRequest<BaseResult<LeaveRequestResult>>;