using ATRIA.Application.Helpers;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Başlık boş bırakılırsa: "Zeynep Arslan'ın toplantısı", "Gül Kara'nın toplantısı", "Ayşe Koç'un toplantısı"
public static class MeetingTitles
{
    public static string Default(string firstName, string lastName)
    {
        return $"{TurkishSuffix.Genitive($"{firstName} {lastName}")} toplantısı";
    }
}