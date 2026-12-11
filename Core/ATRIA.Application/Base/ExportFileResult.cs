namespace ATRIA.Application.Base;

// İndirilecek dosya (Excel, ileride PDF raporları). Endpoint bunu Results.File ile gönderir.
public record ExportFileResult(byte[] Content, string FileName, string ContentType);