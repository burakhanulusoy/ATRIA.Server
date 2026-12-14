using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Queries;

// Geçmiş listesi ile Excel'in ORTAK filtresi (aynı doğrulama ve aynı sorgu)
public interface IMeetingHistoryQuery
{
    DateOnly? From { get; }          // Boşsa: bitişten 30 gün geriye
    DateOnly? To { get; }            // Boşsa: bugün
    MeetingType? Type { get; }
    Guid? DepartmentId { get; }
    string? Search { get; }          // Başlıkta arama
}