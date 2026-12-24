using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.MeetingNotes.Helpers;

// "Bu toplantıda not alınabilir mi?" kuralı TEK yerde: ekran, başlatma ve durdurma işi buna sorar
public static class MeetingNotesPolicy
{
    // Şirketin yapay zekâsı açık mı? Aylık hakkın dolması kapatmaz: süren toplantının notu sonuna kadar alınır.
    public static bool IsAiOpen(CompanyAiState? ai)
    {
        return ai?.Status is CompanyAiStatus.Active or CompanyAiStatus.LimitReached;
    }

    // Gizli toplantıda ve yapay zekâsı kapalı şirkette not almayla ilgili hiçbir şey görünmez
    public static bool IsVisible(Meeting meeting, CompanyAiState? ai)
    {
        return meeting.Type != MeetingType.Secret && IsAiOpen(ai);
    }

    // Hak dolduysa yeni toplantıda açılamaz; bu toplantıda daha önce açıldıysa durdurulup yeniden başlatılabilir
    public static bool HasAllowance(CompanyAiState ai, MeetingNoteSession? session)
    {
        return ai.Status == CompanyAiStatus.Active || session is not null;
    }
}