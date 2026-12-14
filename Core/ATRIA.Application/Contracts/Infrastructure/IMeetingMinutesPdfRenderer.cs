using ATRIA.Application.Features.Meetings.Results;

namespace ATRIA.Application.Contracts.Infrastructure;

// Tutanağı PDF'e çevirir (QuestPDF, Infrastructure'da). İçerik panelle aynı: bakan kişinin yetkisine göre hazırlanmış Minutes.
public interface IMeetingMinutesPdfRenderer
{
    byte[] Render(MeetingMinutesDocument document);
}

// GeneratedAt: Türkiye saatiyle oluşturulma zamanı. CompanyLogo: PNG/JPG; yoksa null.
public record MeetingMinutesDocument(
    string CompanyName,
    byte[]? CompanyLogo,
    DateTime GeneratedAt,
    MeetingMinutesResult Minutes);