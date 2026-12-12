namespace ATRIA.Application.Contracts.Infrastructure;

// Özel mesaj metnini şifreler/çözer. conversationId: şifreli metni o sohbete bağlar
// (başka bir sohbete kopyalanırsa çözülmez).
public interface IMessageEncryptor
{
    string Encrypt(string plainText, Guid conversationId);
    string Decrypt(string encryptedText, Guid conversationId);
}