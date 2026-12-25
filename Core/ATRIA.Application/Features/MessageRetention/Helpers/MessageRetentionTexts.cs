namespace ATRIA.Application.Features.MessageRetention.Helpers;

public static class MessageRetentionTexts
{
    public const string ManagerOnly = "Mesajların saklanma süresini sadece müdür değiştirebilir.";
    public const string PausedNoChange = "Silme durdurulmuşken süre değiştirilemez. Önce silmeyi yeniden açın.";
    public const string AlreadyPaused = "Mesaj silme zaten durdurulmuş.";
    public const string NotPaused = "Mesaj silme zaten açık.";
}