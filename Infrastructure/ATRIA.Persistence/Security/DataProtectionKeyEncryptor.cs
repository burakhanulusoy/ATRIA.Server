using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.DependencyInjection;
using System.Xml.Linq;

namespace ATRIA.Persistence.Security;

// ASP.NET'in ortak anahtarı (Data Protection; bizde Hangfire panelinin girişini mühürler) DataProtectionKeys tablosunda durur:
// bütün API'ler aynı anahtarı kullanır. Bu sınıf anahtarı tabloya yazılmadan önce şifreler. Şifreleme anahtarı
// Secrets.json'daki "MessageEncryption" (mesajlarla aynı); veritabanını ele geçiren kişi ortak anahtarı kullanamaz.
// Kararlar: proje notları, "Redis adımı, 4. adım kararları (26 Aralık 2026)".
public class DataProtectionKeyEncryptor(IMessageEncryptor encryptor) : IXmlEncryptor
{
    // Şifreli metni bu işe bağlayan sabit kimlik (mesajlarda sohbet Id'si). DEĞİŞTİRİLMEZ: eski anahtarlar çözülemez.
    public static readonly Guid Context = new("6f0d2c1e-9a53-4b7e-8c44-2d1b7a5e90f3");

    public EncryptedXmlInfo Encrypt(XElement plaintextElement)
    {
        string encrypted = encryptor.Encrypt(plaintextElement.ToString(SaveOptions.DisableFormatting), Context);
        return new EncryptedXmlInfo(new XElement("atriaEncryptedKey", encrypted), typeof(DataProtectionKeyDecryptor));
    }
}

// Tablodan okunan anahtarı çözer. Bu sınıfı ASP.NET kendisi oluşturur ve kurucuya IServiceProvider verir.
// Sınıfın adı ve yeri tabloda yazılıdır: taşınırsa ya da adı değişirse eski anahtarlar okunamaz.
public class DataProtectionKeyDecryptor(IServiceProvider services) : IXmlDecryptor
{
    public XElement Decrypt(XElement encryptedElement)
    {
        IMessageEncryptor encryptor = services.GetRequiredService<IMessageEncryptor>();
        return XElement.Parse(encryptor.Decrypt(encryptedElement.Value, DataProtectionKeyEncryptor.Context));
    }
}