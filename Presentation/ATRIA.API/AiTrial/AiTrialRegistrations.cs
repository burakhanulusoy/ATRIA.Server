namespace ATRIA.API.AiTrial;

// Toplantı özeti denemesinin kaydı. Program.cs bunu SADECE geliştirmede çağırır.
public static class AiTrialRegistrations
{
    public static IServiceCollection AddAiTrial(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AiTrialOptions>(configuration.GetSection(AiTrialOptions.SectionName));
        services.AddSingleton<AiTrialStore>();

        services.AddHttpClient<AiTrialOpenAiClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.openai.com/");
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddTransient<AiTrialSummarizer>();
        services.AddTransient<AiTrialSummaryRunner>();

        return services;
    }
}