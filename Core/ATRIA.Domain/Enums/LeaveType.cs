namespace ATRIA.Domain.Enums;

public enum LeaveType
{
    Annual = 1,     // Yıllık: bakiyeden düşer
    Excuse = 2,     // Mazeret: bakiyeden düşmez, şirketin yıllık üst sınırı var
    Sick = 3        // Hastalık: sınırsız, geçmiş tarih seçilebilir
}