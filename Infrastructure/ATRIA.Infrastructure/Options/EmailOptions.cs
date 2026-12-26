namespace ATRIA.Infrastructure.Options;

// Secrets.json'daki "EmailOptions" bölümü.
public class EmailOptions
{
    public const string SectionName = "EmailOptions";

    public string Host { get; set; } = string.Empty;          // "smtp.gmail.com"
    public int Port { get; set; }                             // 587 (STARTTLS)
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;      // Gmail uygulama şifresi
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;    // "Atria"
    public string AppUrl { get; set; } = string.Empty;        // E-postadaki giriş düğmesinin adresi
    public bool SendingDisabled { get; set; }                 // Yük testi modu açar: hiçbir e-posta gitmez




}