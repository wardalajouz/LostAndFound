using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Contracts.Stats;
using LostAndFound.Api.Tests.Infrastructure;

namespace LostAndFound.Api.Tests.Stats;

/// <summary>Counts cover the whole database, so each test gets its own.</summary>
public sealed class PublicStatsTests : IAsyncLifetime
{
    private readonly AdminApiFactory _factory = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Guests_see_zeros_on_an_empty_site()
    {
        PublicStatsResponse stats = await _client.GetAsync<PublicStatsResponse>("/api/stats");

        Assert.Equal(new PublicStatsResponse(0, 0), stats);
    }

    [Fact]
    public async Task Counts_visible_posts_and_resolved_ones_as_returned()
    {
        string owner = await _client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());
        await _client.CreatePostAsync(owner, PostApi.Body(type: "Lost"));
        PostResponse resolvedLost = await _client.CreatePostAsync(owner, PostApi.Body(type: "Lost"));
        PostResponse resolvedFound = await _client.CreatePostAsync(owner, PostApi.Body(type: "Found"));
        PostResponse hidden = await _client.CreatePostAsync(owner, PostApi.Body(type: "Found"));
        PostResponse deleted = await _client.CreatePostAsync(owner, PostApi.Body(type: "Found"));
        PostResponse resolvedThenHidden = await _client.CreatePostAsync(owner, PostApi.Body(type: "Lost"));
        foreach (PostResponse post in new[] { resolvedLost, resolvedFound, resolvedThenHidden })
        {
            (await _client.SendAsync(HttpMethod.Post, $"/api/posts/{post.Id}/resolve", owner)).EnsureSuccessStatusCode();
        }

        (await _client.SendAsync(HttpMethod.Delete, $"/api/posts/{deleted.Id}", owner)).EnsureSuccessStatusCode();
        string admin = await _client.AdminTokenAsync();
        (await _client.SetVisibilityAsync(admin, hidden.Id, nameof(PostVisibility.Hidden))).EnsureSuccessStatusCode();
        (await _client.SetVisibilityAsync(admin, resolvedThenHidden.Id, nameof(PostVisibility.Hidden))).EnsureSuccessStatusCode();

        PublicStatsResponse stats = await _client.GetAsync<PublicStatsResponse>("/api/stats");

        Assert.Equal(new PublicStatsResponse(TotalReports: 3, ReturnedItems: 2), stats);
    }
}
