using System.Net;
using LostAndFound.Api.Ai;
using LostAndFound.Api.Contracts.Ai;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>Settings: AI is off unless configured, and a half-configured AI stops the API from starting.</summary>
public sealed class AiSetupTests
{
    [Theory]
    [InlineData("https://ai.findly.test", null, "Ai:ApiKey")]
    [InlineData("https://ai.findly.test", "too-short", "Ai:ApiKey")]
    [InlineData("ftp://ai.findly.test", "long-enough-key-0123456789", "Ai:ServiceUrl")]
    [InlineData("not a url", "long-enough-key-0123456789", "Ai:ServiceUrl")]
    public void Invalid_ai_settings_stop_startup(string url, string? key, string expected)
    {
        using var factory = new SettingsFactory(url, key);

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public async Task Without_settings_ai_is_off_and_the_site_still_works()
    {
        await using var factory = new FindlyApiFactory();
        HttpClient client = factory.CreateClient();
        string token = await client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());

        PostResponse post = await client.CreatePostAsync(token, PostApi.Body(type: "Lost"));
        SmartMatchesResponse matches = await client.GetAsync<SmartMatchesResponse>($"/api/users/me/posts/{post.Id}/matches", token);
        HttpResponseMessage describe = await client.DescribeAsync(token, ImageApi.Jpeg());
        var browse = await client.BrowseAsync("search=Samsung");

        Assert.False(factory.Services.CreateScope().ServiceProvider.GetRequiredService<IAiClient>().IsConfigured);
        Assert.Equal(SmartMatchStatus.Unavailable, matches.Status);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, describe.StatusCode);
        Assert.Contains(browse.Items, p => p.Id == post.Id);
    }

    private sealed class SettingsFactory(string url, string? key) : FindlyApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings
        {
            get
            {
                var settings = new Dictionary<string, string>(base.Settings) { ["Ai:ServiceUrl"] = url };
                if (key is not null)
                {
                    settings["Ai:ApiKey"] = key;
                }

                return settings;
            }
        }
    }
}
