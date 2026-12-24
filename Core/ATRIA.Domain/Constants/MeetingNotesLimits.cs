namespace ATRIA.Domain.Constants;

// Not almanın sayısal kuralları (kararlar: proje notları, "Not alma kararları (24 Aralık 2026)")
public static class MeetingNotesLimits
{
    // Açık unutulmasın diye yöneticiye bu aralıkla "devam etsin mi?" sorulur; süresinde cevap gelmezse not alma durur
    public static readonly TimeSpan AskEvery = TimeSpan.FromHours(2);
    public static readonly TimeSpan AnswerWithin = TimeSpan.FromMinutes(5);

    // "4 kişiden 3'ü kabul etti" odada en az bu kadar kişi varken görünür: azında sayı kimin istemediğini ele verir
    public const int MinPeopleForCount = 4;

    public const int ConsentRetentionYears = 2;
}