using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MeetingNotes.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Services;

// Kişilerin not alma cevapları. Geçerli cevap en yeni satırdır.
public class MeetingNoteConsents(IRepository<MeetingNoteConsent> consentRepository)
{
    // Cevap vermeyen kişi sözlükte yoktur
    public async Task<IReadOnlyDictionary<Guid, MeetingNoteDecision>> GetCurrentAsync(Guid meetingId)
    {
        List<MeetingNoteConsent> consents = await consentRepository.GetWhereAsync(c => c.MeetingId == meetingId);

        return consents
            .GroupBy(c => c.UserId)
            .ToDictionary(g => g.Key, g => g.MaxBy(c => c.CreatedAt)!.Decision);
    }

    // Kişi şu an kabul etmiyorsa null
    public async Task<NoteAcceptance?> FindAcceptanceAsync(Guid meetingId, Guid userId)
    {
        List<MeetingNoteConsent> consents = await consentRepository.GetWhereAsync(c => c.MeetingId == meetingId && c.UserId == userId);
        MeetingNoteConsent? current = consents.MaxBy(c => c.CreatedAt);

        return current?.Decision == MeetingNoteDecision.Accepted
            ? new NoteAcceptance(consents.Where(c => c.Decision == MeetingNoteDecision.Accepted).Min(c => c.CreatedAt), current.CreatedAt)
            : null;
    }

    // KAYDETMEZ, çağıran kaydeder
    public void Record(Meeting meeting, Guid userId, MeetingNoteDecision decision)
    {
        consentRepository.Add(new MeetingNoteConsent
        {
            CompanyId = meeting.CompanyId,
            MeetingId = meeting.Id,
            UserId = userId,
            Decision = decision,
            NoticeVersion = MeetingNotesNotice.CurrentVersion
        });
    }
}