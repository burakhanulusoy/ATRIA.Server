namespace ATRIA.Domain.Constants;

// Müdürün kabul ettiği yapay zekâ yazısının SÜRÜMÜ. Yazı değişince bir artırılır: kabul etmiş müdüre yeniden sorulur,
// cevap verene kadar o şirkette yapay zekâ çalışmaz. Yazının kendisi AiConsentText'te.
//   1: geliştirme için kısa yazı (23 Aralık 2026). Canlıya alırken ayrıntılı metin yazılacak ve hukukçuya onaylatılacak.
public static class AiConsentNotice
{
    public const int CurrentVersion = 1;
}