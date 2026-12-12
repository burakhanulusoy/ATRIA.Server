namespace ATRIA.Application.Options;

// Secrets.json'daki "MessageEncryption". Anahtarlar Base64, her biri 32 bayt (AES-256).
public class MessageEncryptionOptions
{
    public const string SectionName = "MessageEncryption";

    // Yeni mesajlar bu anahtarla şifrelenir
    public string CurrentKeyId { get; set; } = string.Empty;

    // Bütün anahtarlar: eski mesajlar kendi anahtarlarıyla çözülür (anahtar değişiminde eskiler silinmez)
    public Dictionary<string, string> Keys { get; set; } = [];
}