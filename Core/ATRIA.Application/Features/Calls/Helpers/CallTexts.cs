using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Calls.Helpers;

// Arama notunun KISA metni, bakan kişiye göre (sohbet listesindeki önizleme).
// Sohbetin içindeki notu Angular aynı kuralla kendisi yazar (karşı tarafın adıyla: "Ahmet aramayı reddetti").
public static class CallTexts
{
    public static string Preview(MessageCallRow call, Guid viewerId)
    {
        bool viewerIsCaller = call.CallerId == viewerId;

        switch (call.Outcome)
        {
            case CallOutcome.Completed:
                return $"Görüntülü görüşme · {CallRules.DurationMinutes(call.DurationSeconds)} dk";

            case CallOutcome.Declined:
                return viewerIsCaller ? "Arama reddedildi" : "Aramayı reddettiniz";

            default:
                return viewerIsCaller ? "Aradınız, cevap yok" : "Cevapsız görüntülü arama";
        }
    }
}