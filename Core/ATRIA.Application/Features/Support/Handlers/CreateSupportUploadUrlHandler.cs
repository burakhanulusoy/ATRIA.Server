using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Services;
using MediatR;

namespace ATRIA.Application.Features.Support.Handlers;

// Müşteri ve uygulama sahibi ortak. Talep henüz açılmamışken de yüklenebilir: yol talebe değil yükleyen kişiye bağlı.
public class CreateSupportUploadUrlHandler(
    SupportAttachmentService attachmentService,
    ICurrentUserService currentUser) : IRequestHandler<CreateSupportUploadUrlCommand, BaseResult<UploadUrlResult>>
{
    public async Task<BaseResult<UploadUrlResult>> Handle(CreateSupportUploadUrlCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not Guid userId)
        {
            return BaseResult<UploadUrlResult>.Unauthorized("Önce giriş yapın.");
        }

        return BaseResult<UploadUrlResult>.Success(await attachmentService.CreateUploadUrlAsync(userId, request.ContentType));
    }
}