namespace ATRIA.Application.Contracts.Persistence.Models;

// Özetin okuduğu bir konuşma parçası. EncryptedText boşsa bir şey duyulmamıştır ya da yazıya çevrilememiştir (IsFinished false).
public record MeetingSpeechRow(
    string SpeakerName, DateTime SpokenAt, decimal Seconds, string? EncryptedText, bool IsUnclear, bool IsFinished);