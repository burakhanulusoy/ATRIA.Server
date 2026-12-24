using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.MeetingMemories.Models;

// Toplantılardan cevaplanacak istek. Message: kişinin cümlesi, Search: toplantılarda aranacak kısa ifade.
public record MeetingRequest(string Message, string Search, AppUser Asker);

// Yapay zekânın cevabı ve baktığı toplantılar. Reply boşsa kişinin görebildiği, aranabilir bir toplantı yok.
public record MeetingReply<T>(T? Reply, IReadOnlyList<RememberedMeeting> Meetings) where T : class;