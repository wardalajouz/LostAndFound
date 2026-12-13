using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Tests.Infrastructure;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>Browse search also finds reports with the same meaning, and falls back to word search when AI is unavailable.</summary>
public sealed class SemanticSearchTests : IAsyncLifetime
{
    private readonly SlowSearchFactory _factory = new();
    private HttpClient _client = null!;
    private string _token = null!;
    private PostResponse _wallet = null!;
    private PostResponse _keys = null!;
    private PostResponse _phone = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        _token = await _client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());
        _wallet = await _client.CreatePostAsync(_token, PostApi.Body(type: "Found", itemName: "Wallet", color: "Brown", description: "Leather wallet", brand: null));
        _keys = await _client.CreatePostAsync(_token, PostApi.Body(type: "Lost", itemName: "Keys", category: "Keys", color: "Silver", description: "Three keys on a ring", brand: null));
        _phone = await _client.CreatePostAsync(_token, PostApi.Body(type: "Found", itemName: "Samsung phone", color: "Black", description: "Cracked screen", brand: null));
        await _factory.IndexAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<List<Guid>> SearchAsync(string query) =>
        (await _client.BrowseAsync(query)).Items.Select(p => p.Id).ToList();

    [Fact]
    public async Task Arabic_search_finds_an_english_report()
    {
        Assert.Equal([_wallet.Id], await SearchAsync("search=محفظة بنية"));
    }

    [Fact]
    public async Task Word_search_still_works_alongside()
    {
        Assert.Equal([_phone.Id], await SearchAsync("search=Samsung"));
    }

    [Fact]
    public async Task Filters_still_apply_to_meaning_matches()
    {
        Assert.Empty(await SearchAsync("search=محفظة بنية&type=Lost"));
        Assert.Equal([_keys.Id], await SearchAsync("search=مفاتيح&type=Lost"));
    }

    [Fact]
    public async Task Unrelated_reports_are_not_added()
    {
        Assert.Empty(await SearchAsync("search=umbrella"));
    }

    [Fact]
    public async Task Total_count_includes_meaning_matches()
    {
        Assert.Equal(1, (await _client.BrowseAsync("search=محفظة")).TotalCount);
    }

    [Fact]
    public async Task Ai_service_down_falls_back_to_word_search()
    {
        _factory.Ai.Available = false;

        Assert.Empty(await SearchAsync("search=محفظة"));
        Assert.Equal([_phone.Id], await SearchAsync("search=Samsung"));
    }

    [Fact]
    public async Task A_slow_ai_service_does_not_hold_up_browse()
    {
        _factory.Ai.Delay = TimeSpan.FromSeconds(10);
        var timer = System.Diagnostics.Stopwatch.StartNew();

        List<Guid> results = await SearchAsync("search=Samsung");

        Assert.Equal([_phone.Id], results);
        Assert.InRange(timer.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Reports_not_yet_indexed_are_found_by_words_only()
    {
        PostResponse bag = await _client.CreatePostAsync(_token, PostApi.Body(itemName: "Wallet bag", description: "Small wallet bag"));

        Assert.Contains(bag.Id, await SearchAsync("search=wallet"));
        Assert.DoesNotContain(bag.Id, await SearchAsync("search=محفظة"));
    }

    [Fact]
    public async Task Without_search_text_the_ai_is_not_called()
    {
        _factory.Ai.TextsEmbedded.Clear();

        await SearchAsync("type=Found");

        Assert.Empty(_factory.Ai.TextsEmbedded);
    }

    private sealed class SlowSearchFactory : AiApiFactory
    {
        protected override IReadOnlyDictionary<string, string> AiSettings =>
            new Dictionary<string, string>(base.AiSettings) { ["Ai:SearchTimeoutSeconds"] = "1" };
    }
}
