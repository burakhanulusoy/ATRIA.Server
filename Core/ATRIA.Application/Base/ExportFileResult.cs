namespace ATRIA.Application.Base;

// İndirilecek dosya (Excel ve PDF raporları). Endpoint bunu Results.File ile gönderir.
public record ExportFileResult(byte[] Content, string FileName, string ContentType);