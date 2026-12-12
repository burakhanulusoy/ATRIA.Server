using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Bir sohbet: kanal ya da özel sohbet. Mesajlaşma kodu her türü aynı yapıyla işler.
public class Conversation : CompanyEntity
{
    public ConversationType Type { get; set; }

    // Kanal adı ve açıklaması ("yazilim-kati"). Özel sohbette boş.
    public string? Name { get; set; }
    public string? Description { get; set; }

    // Departman kanalının departmanı. Üyelik buradan HESAPLANIR (o departmanda kim varsa).
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Özel sohbet anahtarı: iki kişinin Id'si küçükten büyüğe, "küçükId:büyükId".
    // İki kişi arasında tek sohbet olsun diye şirket içinde tekil.
    public string? DirectKey { get; set; }

    // Son mesajın zamanı: sohbet listesi buna göre sıralanır (en yeni üstte)
    public DateTime? LastMessageAt { get; set; }

    public ICollection<Message> Messages { get; set; } = [];
    public ICollection<ConversationMember> Members { get; set; } = [];
}