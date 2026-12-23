namespace ATRIA.Application.Behaviors;

// Bu süreden uzun süren istek yavaş sayılır ve uyarı olarak loglanır (LoggingBehavior ve API'nin istek satırı)
public static class SlowRequest
{
    public const int ThresholdMs = 1000;
}