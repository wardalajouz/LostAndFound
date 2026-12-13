using LostAndFound.Api.Ai;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LostAndFound.Api.Tests.Infrastructure;

/// <summary>
/// An API with the AI features switched on and <see cref="FakeAiClient"/> in place of the AI service.
/// Background indexing is off; tests run it step by step with <see cref="IndexAsync"/>.
/// </summary>
public class AiApiFactory : FindlyApiFactory
{
    public AiApiFactory()
    {
    }

    protected AiApiFactory(TestDatabase database) : base(database)
    {
    }

    public FakeAiClient Ai { get; } = new();

    protected virtual IReadOnlyDictionary<string, string> AiSettings => new Dictionary<string, string>
    {
        ["Ai:ServiceUrl"] = "https://ai.findly.test",
        ["Ai:ApiKey"] = "test-ai-key-0123456789",
        ["Ai:IndexingEnabled"] = "false",
        ["Ai:SearchThreshold"] = "0.45",
        ["AdminSeed:Email"] = AdminApiFactory.AdminEmail,
        ["AdminSeed:Password"] = AdminApiFactory.AdminPassword
    };

    protected override IReadOnlyDictionary<string, string> Settings
    {
        get
        {
            var settings = new Dictionary<string, string>(base.Settings);
            foreach ((string key, string value) in AiSettings)
            {
                settings[key] = value;
            }

            return settings;
        }
    }

    /// <summary>Indexes every waiting report, as the background worker would.</summary>
    public async Task<int> IndexAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AiIndexer>().IndexPendingAsync(100, CancellationToken.None);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAiClient>();
            services.AddSingleton<IAiClient>(Ai);
        });
    }
}
