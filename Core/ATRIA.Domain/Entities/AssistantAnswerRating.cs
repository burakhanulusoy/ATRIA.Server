using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir cevaba verilen 👍 ya da 👎 (cevap başına tek satır). Kimin verdiği, soru ve cevap burada YOK:
// uygulama sahibi sadece yüzdeyi ve oy sayısını görür. Mesaj silinince de kalır, yüzde değişmesin.
public class AssistantAnswerRating : CompanyEntity
{
    public Guid MessageId { get; set; }

    public AssistantRating Rating { get; set; }
}