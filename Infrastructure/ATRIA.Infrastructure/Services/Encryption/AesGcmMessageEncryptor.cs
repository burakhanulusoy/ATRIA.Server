using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace ATRIA.Infrastructure.Services.Encryption;

// AES-256-GCM ile şifreleme. Saklanan biçim: "{anahtarId}:{Base64(nonce | etiket | şifreli metin)}"
//
// - Nonce (12 bayt): her mesajda YENİ ve rastgele. Aynı metin iki kez şifrelense bile sonuç farklı olur.
//   GCM'de aynı anahtarla aynı nonce'un iki kez kullanılması güvenliği bozar; rastgele 12 bayt bunu pratikte imkânsız kılar.
// - Etiket (16 bayt): bütünlük mührü. Şifreli metin değiştirilirse çözme hata verir.
// - Associated data: sohbet Id'si. Şifrelenmez ama mühre dahildir; başka sohbet Id'siyle çözülmeye çalışılırsa hata verir.
public class AesGcmMessageEncryptor : IMessageEncryptor
{
    private const int KeySize = 32;      // AES-256
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string currentKeyId;
    private readonly Dictionary<string, byte[]> keys = [];

    // Anahtarlar uygulama açılırken bir kez okunur ve doğrulanır: hatalı anahtarla uygulama hiç başlamaz
    // (yanlış anahtarla şifrelenmiş mesajlar oluşmasındansa açılışta hata vermek çok daha iyi).
    public AesGcmMessageEncryptor(IOptions<MessageEncryptionOptions> options)
    {
        MessageEncryptionOptions settings = options.Value;

        foreach (var (keyId, base64Key) in settings.Keys)
        {
            byte[] key = Convert.FromBase64String(base64Key);
            if (key.Length != KeySize)
            {
                throw new InvalidOperationException($"Mesaj şifreleme anahtarı '{keyId}' 32 bayt olmalı.");
            }

            keys[keyId] = key;
        }

        if (!keys.ContainsKey(settings.CurrentKeyId))
        {
            throw new InvalidOperationException("Mesaj şifreleme anahtarı bulunamadı. Secrets.json'daki 'MessageEncryption' bölümünü kontrol edin.");
        }

        currentKeyId = settings.CurrentKeyId;
    }

    public string Encrypt(string plainText, Guid conversationId)
    {
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] cipherBytes = new byte[plainBytes.Length];
        byte[] tag = new byte[TagSize];

        // AesGcm nesnesi her işlemde yeniden oluşturulur: aynı nesnenin birden fazla thread'de
        // paylaşılmasından kaynaklanacak sorunlar olmaz (oluşturması çok ucuz).
        using (var aes = new AesGcm(keys[currentKeyId], TagSize))
        {
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag, conversationId.ToByteArray());
        }

        // Tek dizide birleştir: [nonce][etiket][şifreli metin]
        byte[] payload = new byte[NonceSize + TagSize + cipherBytes.Length];
        nonce.CopyTo(payload, 0);
        tag.CopyTo(payload, NonceSize);
        cipherBytes.CopyTo(payload, NonceSize + TagSize);

        return $"{currentKeyId}:{Convert.ToBase64String(payload)}";
    }

    public string Decrypt(string encryptedText, Guid conversationId)
    {
        // "k1:Qm9..." -> anahtar Id'si ve veri
        int separator = encryptedText.IndexOf(':');
        string keyId = encryptedText[..separator];
        byte[] payload = Convert.FromBase64String(encryptedText[(separator + 1)..]);

        if (!keys.TryGetValue(keyId, out byte[]? key))
        {
            throw new InvalidOperationException($"'{keyId}' anahtarı bulunamadı; bu mesaj çözülemez.");
        }

        // Diziyi parçalarına ayır (Span: kopyalamadan, aynı bellek üzerinde bakış)
        ReadOnlySpan<byte> nonce = payload.AsSpan(0, NonceSize);
        ReadOnlySpan<byte> tag = payload.AsSpan(NonceSize, TagSize);
        ReadOnlySpan<byte> cipherBytes = payload.AsSpan(NonceSize + TagSize);
        byte[] plainBytes = new byte[cipherBytes.Length];

        // Mühür tutmazsa (metin değiştirilmiş ya da başka sohbetin Id'si) AuthenticationTagMismatchException fırlar
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes, conversationId.ToByteArray());
        }

        return Encoding.UTF8.GetString(plainBytes);
    }
}