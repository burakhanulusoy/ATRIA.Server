namespace ATRIA.Application.Features.Messaging.Helpers;

// İki kişinin özel sohbet anahtarı. Sıra önemsiz: Ahmet+Elif ve Elif+Ahmet aynı anahtarı verir.
public static class DirectKey
{
    public static string For(Guid firstUserId, Guid secondUserId)
    {
        // CompareTo: küçük olan önce. Böylece iki yönden de aynı metin oluşur.
        if (firstUserId.CompareTo(secondUserId) < 0)
        {
            return $"{firstUserId}:{secondUserId}";
        }

        return $"{secondUserId}:{firstUserId}";
    }
}