namespace ATRIA.Domain.Enums;

// Yapay zekânın yaptığı işler. Her işin modeli ayrı seçilir, masrafı ayrı yazılır.
// Veritabanında metin olarak tutulur.
public enum AiJob
{
    Transcription = 1,   // Sesi yazıya çevirme
    Summary = 2,         // Toplantı özeti
    Assistant = 3,       // Asistan soruları
    Search = 4           // Toplantılarda arama
}