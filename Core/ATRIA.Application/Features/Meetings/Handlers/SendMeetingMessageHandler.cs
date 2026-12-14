using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantı sohbeti: içerideki herkes yazar ve okur. Mesaj içerideki herkese SignalR ile gider (gönderen dahil:
// Angular mesajı Id'siyle tanır, iki kez eklemez). Gizli toplantının sohbeti toplantı bitince kalıcı silinir (MeetingCloser).
public class SendMeetingMessageHandler(
    MeetingAccessService meetingAccess,
    IRepository<MeetingMessage> messageRepository,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<SendMeetingMessageCommand, BaseResult<MeetingMessageResult>>
{
    public async Task<BaseResult<MeetingMessageResult>> Handle(SendMeetingMessageCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForParticipantAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<MeetingMessageResult>();
        }

        var message = new MeetingMessage
        {
            CompanyId = access.Meeting.CompanyId,
            MeetingId = access.Meeting.Id,
            SenderId = access.Viewer.UserId,
            Content = request.Content.Trim()
        };
        messageRepository.Add(message);
        await unitOfWork.SaveChangesAsync(cancellationToken);   // CreatedAt burada dolar

        var result = new MeetingMessageResult
        {
            Id = message.Id,
            SenderId = message.SenderId,
            SenderName = access.Viewer.FullName,
            Content = message.Content,
            SentAt = message.CreatedAt
        };

        await notifications.ChatMessageAsync(access.Meeting, result);

        return BaseResult<MeetingMessageResult>.Success(result);
    }
}