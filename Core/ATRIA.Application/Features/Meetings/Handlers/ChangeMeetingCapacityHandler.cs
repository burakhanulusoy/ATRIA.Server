using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Services;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantı sırasında kapasite (2-50 arası: validator). Odadakilerin sayısının altına inemez: kimse dışarı atılmaz.
// LiveKit odası her zaman en fazla 50 kişiyle açılır; toplantının kendi kapasitesini "Katıl" kontrol eder.
public class ChangeMeetingCapacityHandler(
    MeetingAccessService meetingAccess,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork) : IRequestHandler<ChangeMeetingCapacityCommand, BaseResult<int>>
{
    public async Task<BaseResult<int>> Handle(ChangeMeetingCapacityCommand request, CancellationToken cancellationToken)
    {
        MeetingAccess access = await meetingAccess.ForOwnerAsync(request.MeetingId);
        if (!access.IsAllowed)
        {
            return access.ToFailure<int>();
        }

        int connectedCount = access.Meeting.Participants.Count(p => p.IsConnected);
        if (request.Capacity < connectedCount)
        {
            return BaseResult<int>.Fail("Capacity", $"Şu an odada {connectedCount} kişi var; kapasite bunun altına düşürülemez.", ErrorType.Validation);
        }

        access.Meeting.Capacity = request.Capacity;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.MeetingsChangedAsync(access.Meeting);   // Listelerdeki "6/10 kişi"

        return BaseResult<int>.Success(request.Capacity);
    }
}