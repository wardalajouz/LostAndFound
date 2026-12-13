using Microsoft.Extensions.Options;

namespace LostAndFound.Api.Ai;

public static class AiServiceCollectionExtensions
{
    public static IServiceCollection AddAi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AiOptions>()
            .Bind(configuration.GetSection(AiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<HttpAiClient>((provider, http) =>
        {
            AiOptions options = provider.GetRequiredService<IOptions<AiOptions>>().Value;
            if (options.IsConfigured)
            {
                // A trailing slash makes relative paths such as "embed/text" keep any path in the URL.
                http.BaseAddress = new Uri(options.ServiceUrl!.TrimEnd('/') + "/");
                http.DefaultRequestHeaders.Add(HttpAiClient.ApiKeyHeader, options.ApiKey);
            }

            http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddScoped<IAiClient>(provider =>
            provider.GetRequiredService<IOptions<AiOptions>>().Value.IsConfigured
                ? provider.GetRequiredService<HttpAiClient>()
                : new DisabledAiClient());

        return services
            .AddScoped<SmartMatcher>()
            .AddScoped<SemanticSearch>()
            .AddScoped<AiIndexer>()
            .AddHostedService<AiIndexingWorker>();
    }
}
