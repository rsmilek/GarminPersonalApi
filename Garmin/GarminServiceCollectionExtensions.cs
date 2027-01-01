using Microsoft.Extensions.Options;

namespace GarminPersonalApi.Garmin;

public static class GarminServiceCollectionExtensions
{
    public static IServiceCollection AddGarminClient(this IServiceCollection services)
    {
        services.AddOptions<GarminOptions>()
            .BindConfiguration(GarminOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<GarminTokenProvider>();
        services.AddTransient<GarminAuthHandler>();
        services.AddScoped<IGarminClient, GarminApiService>();
        services.AddScoped<ActivityStatsService>();

        // The Garmin token client has no auth handler, so requesting a token cannot recurse.
        services.AddHttpClient(GarminTokenProvider.HttpClientName, ConfigureHttpClient);

        // The Garmin client uses the auth handler to attach tokens to requests.
        services.AddHttpClient<GarminClient>(ConfigureHttpClient)
            .AddHttpMessageHandler<GarminAuthHandler>();

        return services;
    }

    private static void ConfigureHttpClient(IServiceProvider serviceProvider, HttpClient httpClient)
    {
        var options = serviceProvider.GetRequiredService<IOptions<GarminOptions>>().Value;
        httpClient.BaseAddress = new Uri(options.BaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    }
}
