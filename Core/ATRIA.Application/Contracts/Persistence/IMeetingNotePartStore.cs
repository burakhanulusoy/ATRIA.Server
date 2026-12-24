using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Konuşma parçalarının kaydı. Hepsi hemen yazılır (UnitOfWork beklemez): aynı parçayı iki istek birden işlemesin.
public interface IMeetingNotePartStore
{
    // Parçayı işlemek için ayırır. abandonedBefore: bu andan önce başlayıp bitmemiş işlem yarım kalmış sayılır, yeniden ayrılabilir.
    // Claimed dönerse part.Id kaydın Id'sidir.
    Task<MeetingNotePartClaim> ClaimAsync(MeetingNotePart part, DateTime abandonedBefore, CancellationToken cancellationToken = default);

    Task FinishAsync(Guid id, string? encryptedText, bool isUnclear);
    Task MarkWaitingAsync(Guid id);

    // Kişinin bu toplantıda gönderdiği toplam saniye. exceptPartId: yeniden gönderilen parça iki kez sayılmasın.
    Task<decimal> GetSecondsAsync(Guid meetingId, Guid userId, Guid exceptPartId, CancellationToken cancellationToken = default);

    // Kişinin son parçalarının ses durumu, en yeni önce
    Task<IReadOnlyList<bool>> GetLastUnclearFlagsAsync(Guid meetingId, Guid userId, int take, CancellationToken cancellationToken = default);

    // Toplantıya katılanların adları: model duyunca doğru yazsın diye
    Task<IReadOnlyList<string>> GetParticipantNamesAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Tarayıcıda uzun süre bekleyen konuşma silindi: özet eksik olacak
    Task MarkSpeechLostAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // ---------- Özet ----------
    // Bütün parçalar, söyleniş sırasıyla
    Task<IReadOnlyList<MeetingSpeechRow>> GetSpeechAsync(Guid meetingId, CancellationToken cancellationToken = default);

    Task<bool> HasAnyAsync(Guid meetingId, CancellationToken cancellationToken = default);

    Task<bool> HasUnfinishedAsync(Guid meetingId, CancellationToken cancellationToken = default);
    Task DeleteForMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Saatlik iş, bütün şirketler. Bir parçası eskiyen toplantının konuşması BÜTÜNÜYLE silinir:
    // yarım metinden özet çıkmasın.
    Task<int> DeleteBeforeAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);
}

public enum MeetingNotePartClaim
{
    Claimed = 1,
    InProgress = 2,   // Başka bir istek şu an aynı parçayı işliyor
    AlreadyFinished = 3
}