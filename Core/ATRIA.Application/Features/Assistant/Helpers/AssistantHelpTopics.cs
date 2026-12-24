using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Results;

namespace ATRIA.Application.Features.Assistant.Helpers;

// "Neler yapabilirim?" penceresi (onaylı AssistantHelp tasarımı). Asistan'a yeni bir iş öğretilirse buraya da eklenir.
public static class AssistantHelpTopics
{
    public static readonly IReadOnlyList<AssistantHelpTopic> All =
    [
        new AssistantHelpTopic("Toplantılar",
        [
            new AssistantHelpExample("Bu hafta ne karar alındı?"),
            new AssistantHelpExample("Hangi konular açık kaldı?"),
            new AssistantHelpExample("… için ne karar almıştık?")
        ]),
        new AssistantHelpTopic("Yazı yardımı",
        [
            new AssistantHelpExample("Bu yazıyı düzelt: …"),
            new AssistantHelpExample("Daha resmî yaz: …"),
            new AssistantHelpExample("İngilizceye çevir: …")
        ]),
        new AssistantHelpTopic("İznim ve görevlerim",
        [
            Ready(AssistantQuestion.LeaveBalance),
            Ready(AssistantQuestion.WeekTasks),
            Ready(AssistantQuestion.OnLeaveToday)
        ]),
        new AssistantHelpTopic("Toplantıya hazırlık",
        [
            new AssistantHelpExample("Beni … toplantısına hazırla"),
            new AssistantHelpExample("… için gündem hazırla"),
            new AssistantHelpExample("Son kararları e-posta yap")
        ])
    ];

    // Hazır düğme: haktan düşmez
    private static AssistantHelpExample Ready(AssistantQuestion question)
    {
        return new AssistantHelpExample(AssistantTexts.ForQuestion(question), question);
    }
}