namespace ATRIA.Domain.Enums;

public enum ConversationType
{
    CompanyChannel = 1,      // #genel-duyurular: bütün şirket okur, müdür ve İK yazar
    DepartmentChannel = 2,   // #yazilim-kati: departman + İK + müdür
    Direct = 3               // Özel sohbet: sadece iki kişi (metin şifreli)
}