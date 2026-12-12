namespace ATRIA.Application.Constants;

// Sohbette gönderilebilen dosya türleri ve uzantıları. Hepsi dosya imzasıyla doğrulanabilen türler.
public static class ChatFileTypes
{
    private static readonly Dictionary<string, string> Extensions = new()
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/gif"] = ".gif",
        ["image/webp"] = ".webp",
        ["application/pdf"] = ".pdf",
        ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = ".docx",
        ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = ".xlsx",
        ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = ".pptx",
        ["application/zip"] = ".zip"
    };

    public static bool IsAllowed(string contentType)
    {
        return Extensions.ContainsKey(contentType);
    }

    public static string GetExtension(string contentType)
    {
        return Extensions[contentType];
    }

    // Fotoğraflar sohbet içinde önizlenir; diğerleri dosya kartı olarak görünür
    public static bool IsImage(string contentType)
    {
        return contentType.StartsWith("image/");
    }
}