using System.Net;
using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Ai;
using LostAndFound.Api.Contracts.Common;
using LostAndFound.Api.Contracts.Notifications;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>
/// Smart Match: the API picks the candidates and the AI scores them. Both owners hear about a match,
/// and the owner can see the matches on the Smart Matches page.
/// </summary>
public sealed class SmartMatchTests : IAsyncLifetime
{
    private readonly AiApiFactory _factory = new();
    private HttpClient _client = null!;
    private string _loser = null!;
    private string _finder = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        (_loser, _, _) = await _client.NewAccountAsync("Lana Loser");
        (_finder, _, _) = await _client.NewAccountAsync("Fadi Finder");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static Dictionary<string, object?> Wallet(string type, string date = "2026-11-02", string category = "Accessories") =>
        PostApi.Body(type: type, itemName: "Brown wallet", category: category, color: "Brown",
            description: "Brown leather wallet with a black band", dateOccurred: date, brand: null);

    private static Dictionary<string, object?> Phone(string type) =>
        PostApi.Body(type: type, itemName: "Samsung phone", category: "Accessories", description: "Cracked screen protector", dateOccurred: "2026-11-02");

    private async Task<List<NotificationResponse>> MatchNotificationsAsync(string token) =>
        (await _client.NotificationsAsync(token, language: "en")).Items.Where(n => n.Type == NotificationType.SimilarItemFound).ToList();

    [Fact]
    public async Task Both_owners_are_told_about_a_match()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _factory.IndexAsync();
        PostResponse found = await _client.CreatePostAsync(_finder, Wallet("Found", "2026-11-02"));
        await _factory.IndexAsync();

        NotificationResponse toLoser = Assert.Single(await MatchNotificationsAsync(_loser));
        NotificationResponse toFinder = Assert.Single(await MatchNotificationsAsync(_finder));

        Assert.Equal(found.Id, toLoser.PostId);
        Assert.Equal(lost.Id, toFinder.PostId);
        Assert.Equal("Possible match", toLoser.Title);
        Assert.Equal("\"Brown wallet\" might match one of your reports. Open it to check.", toLoser.Message);
        Assert.False(toLoser.IsRead);
    }

    [Fact]
    public async Task Notification_text_is_in_arabic_too()
    {
        await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();

        NotificationResponse arabic = (await _client.NotificationsAsync(_loser, language: "ar")).Items.Single(n => n.Type == NotificationType.SimilarItemFound);

        Assert.Equal("تطابق محتمل", arabic.Title);
        Assert.Equal("قد يكون \"Brown wallet\" مطابقاً لأحد بلاغاتك. افتحه للتأكد.", arabic.Message);
    }

    [Fact]
    public async Task Different_items_do_not_match()
    {
        await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _client.CreatePostAsync(_finder, Phone("Found"));
        await _factory.IndexAsync();

        Assert.Empty(await MatchNotificationsAsync(_loser));
        Assert.Empty(await MatchNotificationsAsync(_finder));
    }

    [Fact]
    public async Task Indexing_again_does_not_repeat_the_notification()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();

        var update = PostApi.UpdateBody(Wallet("Lost", "2026-11-01"));
        update["additionalLocationDetails"] = "Near the stairs";
        (await _client.SendAsync(HttpMethod.Put, $"/api/posts/{lost.Id}", _loser, update)).EnsureSuccessStatusCode();
        await _factory.IndexAsync();

        Assert.Single(await MatchNotificationsAsync(_loser));
        Assert.Single(await MatchNotificationsAsync(_finder));
    }

    [Fact]
    public async Task Users_who_turned_match_alerts_off_are_not_told()
    {
        await _client.UpdateSettingsAsync(_finder, new { language = "English", notifyOnNewMessage = true, notifyOnSimilarItem = false, notifyOnPostUpdate = true });
        await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();

        Assert.Single(await MatchNotificationsAsync(_loser));
        Assert.Empty(await MatchNotificationsAsync(_finder));
    }

    [Fact]
    public async Task Only_sensible_candidates_are_sent_to_the_ai()
    {
        (string other, _, _) = await _client.NewAccountAsync();
        string admin = await _client.AdminTokenAsync();
        PostResponse good = await _client.CreatePostAsync(_finder, Wallet("Found", "2026-11-02"));
        PostResponse sameDay = await _client.CreatePostAsync(other, Wallet("Found", "2026-11-01"));
        PostResponse foundBeforeLost = await _client.CreatePostAsync(_finder, Wallet("Found", "2026-10-31"));
        PostResponse otherCategory = await _client.CreatePostAsync(_finder, Wallet("Found", category: "Bags"));
        PostResponse sameType = await _client.CreatePostAsync(_finder, Wallet("Lost"));
        PostResponse ownReport = await _client.CreatePostAsync(_loser, Wallet("Found"));
        PostResponse resolved = await _client.CreatePostAsync(_finder, Wallet("Found"));
        PostResponse hidden = await _client.CreatePostAsync(_finder, Wallet("Found"));
        PostResponse deleted = await _client.CreatePostAsync(_finder, Wallet("Found"));
        (await _client.SendAsync(HttpMethod.Post, $"/api/posts/{resolved.Id}/resolve", _finder)).EnsureSuccessStatusCode();
        (await _client.SetVisibilityAsync(admin, hidden.Id, nameof(PostVisibility.Hidden))).EnsureSuccessStatusCode();
        (await _client.SendAsync(HttpMethod.Delete, $"/api/posts/{deleted.Id}", _finder)).EnsureSuccessStatusCode();
        await _factory.IndexAsync();
        (string leaver, _, _) = await _client.NewAccountAsync();
        PostResponse ofDeletedAccount = await _client.CreatePostAsync(leaver, Wallet("Found"));
        await _factory.IndexAsync();
        (await _client.DeleteAccountAsync(leaver, ApiClientExtensions.ValidPassword)).EnsureSuccessStatusCode();
        PostResponse notIndexedYet = await _client.CreatePostAsync(_finder, Wallet("Found"));
        _factory.Ai.MatchCalls.Clear();

        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _factory.WithDbAsync(db => db.Posts.Where(p => p.Id != lost.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.NeedsAiIndexing, false)));
        await _factory.IndexAsync();

        var call = Assert.Single(_factory.Ai.MatchCalls);
        Assert.Equal(lost.Id, call.Query.Id);
        Assert.Equal(new[] { good.Id, sameDay.Id }.Order(), call.Candidates.Select(c => c.Id).Order());
        Assert.Equal(3, call.TopK);
        Assert.Equal("Accessories", call.Query.Category);
        Assert.Equal(PostApi.LibraryLocationId, call.Query.CampusLocationId);
        _ = (foundBeforeLost, otherCategory, sameType, ownReport, ofDeletedAccount, notIndexedYet);
    }

    [Fact]
    public async Task A_found_report_is_compared_with_lost_reports_from_that_day_or_earlier()
    {
        PostResponse earlier = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        PostResponse later = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-05"));
        await _factory.IndexAsync();
        _factory.Ai.MatchCalls.Clear();

        await _client.CreatePostAsync(_finder, Wallet("Found", "2026-11-03"));
        await _factory.IndexAsync();

        Assert.Equal([earlier.Id], Assert.Single(_factory.Ai.MatchCalls).Candidates.Select(c => c.Id));
        _ = later;
    }

    [Fact]
    public async Task Photo_vectors_are_sent_with_the_reports()
    {
        PostResponse found = await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _client.UploadPostImagesOkAsync(found.Id, _finder, ImageApi.Jpeg(TestImages.Jpeg(color: TestImages.Red)));
        await _factory.IndexAsync();
        _factory.Ai.MatchCalls.Clear();

        await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _factory.IndexAsync();

        var call = Assert.Single(_factory.Ai.MatchCalls);
        Assert.Empty(call.Query.ImageVectors);
        Assert.Equal(768, Assert.Single(Assert.Single(call.Candidates).ImageVectors).Length);
    }

    [Fact]
    public async Task At_most_the_configured_number_of_newest_candidates_is_sent()
    {
        await using var factory = new FewCandidatesFactory();
        HttpClient client = factory.CreateClient();
        (string finder, _, _) = await client.NewAccountAsync();
        (string loser, _, _) = await client.NewAccountAsync();
        var created = new List<Guid>();
        for (int i = 0; i < 4; i++)
        {
            created.Add((await client.CreatePostAsync(finder, Wallet("Found"))).Id);
        }

        await factory.IndexAsync();
        factory.Ai.MatchCalls.Clear();
        await client.CreatePostAsync(loser, Wallet("Lost", "2026-11-01"));
        await factory.IndexAsync();

        Assert.Equal(created.TakeLast(2).Order(), Assert.Single(factory.Ai.MatchCalls).Candidates.Select(c => c.Id).Order());
    }

    [Fact]
    public async Task Hidden_or_resolved_reports_are_indexed_but_not_matched()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        (await _client.SendAsync(HttpMethod.Post, $"/api/posts/{lost.Id}/resolve", _loser)).EnsureSuccessStatusCode();
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        _factory.Ai.MatchCalls.Clear();

        await _factory.IndexAsync();

        Assert.DoesNotContain(_factory.Ai.MatchCalls, c => c.Query.Id == lost.Id);
        Assert.Empty(await MatchNotificationsAsync(_loser));
    }

    [Fact]
    public async Task Matching_failure_keeps_the_report_waiting_and_it_is_retried()
    {
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        // The service stops after the vectors are made, so the match request fails.
        _factory.Ai.DuringEmbedText = () =>
        {
            _factory.Ai.Available = false;
            return Task.CompletedTask;
        };

        await Assert.ThrowsAsync<LostAndFound.Api.Ai.AiUnavailableException>(() => _factory.IndexAsync());
        bool waiting = false;
        await _factory.WithDbAsync(async db => waiting = await db.Posts.Where(p => p.Id == lost.Id).Select(p => p.NeedsAiIndexing).SingleAsync());
        _factory.Ai.DuringEmbedText = null;
        _factory.Ai.Available = true;
        await _factory.IndexAsync();

        Assert.True(waiting);
        Assert.Single(await MatchNotificationsAsync(_loser));
    }

    // ---------- Smart Matches page ----------

    [Fact]
    public async Task Page_shows_matches_best_first_with_scores()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        PostResponse close = await _client.CreatePostAsync(_finder, Wallet("Found"));
        var similar = Wallet("Found");
        similar["description"] = "A brown wallet";
        PostResponse less = await _client.CreatePostAsync(_finder, similar);
        await _factory.IndexAsync();

        SmartMatchesResponse page = await _client.MatchesAsync(_loser, lost.Id);

        Assert.Equal(SmartMatchStatus.Ready, page.Status);
        Assert.Equal([close.Id, less.Id], page.Matches.Select(m => m.Post.Id));
        Assert.True(page.Matches[0].Score > page.Matches[1].Score);
        Assert.InRange(page.Matches[0].Score, 0, 1);
        Assert.Equal("Brown wallet", page.Matches[0].Post.ItemName);
        Assert.Equal(PostType.Found, page.Matches[0].Post.Type);
    }

    [Fact]
    public async Task Page_says_pending_until_the_report_is_indexed()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost"));

        Assert.Equal(SmartMatchStatus.Pending, (await _client.MatchesAsync(_loser, lost.Id)).Status);
    }

    [Fact]
    public async Task Page_says_unavailable_when_the_ai_service_is_down()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost"));
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();
        _factory.Ai.Available = false;

        SmartMatchesResponse page = await _client.MatchesAsync(_loser, lost.Id);

        Assert.Equal(SmartMatchStatus.Unavailable, page.Status);
        Assert.Empty(page.Matches);
    }

    [Fact]
    public async Task Page_never_shows_a_report_that_is_no_longer_public()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _factory.IndexAsync();
        _factory.Ai.Score = (_, _) => 1.0;
        PostResponse found = await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();
        await _factory.WithDbAsync(db => db.Posts.Where(p => p.Id == found.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PostStatus.Resolved)));

        SmartMatchesResponse page = await _client.MatchesAsync(_loser, lost.Id);

        Assert.Equal(SmartMatchStatus.Ready, page.Status);
        Assert.Empty(page.Matches);
    }

    [Fact]
    public async Task Resolved_report_has_no_matches_to_show()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost", "2026-11-01"));
        await _client.CreatePostAsync(_finder, Wallet("Found"));
        await _factory.IndexAsync();
        (await _client.SendAsync(HttpMethod.Post, $"/api/posts/{lost.Id}/resolve", _loser)).EnsureSuccessStatusCode();
        _factory.Ai.MatchCalls.Clear();

        SmartMatchesResponse page = await _client.MatchesAsync(_loser, lost.Id);

        Assert.Equal((SmartMatchStatus.Ready, 0), (page.Status, page.Matches.Count));
        Assert.Empty(_factory.Ai.MatchCalls);
    }

    [Fact]
    public async Task Other_users_reports_are_404()
    {
        PostResponse lost = await _client.CreatePostAsync(_loser, Wallet("Lost"));
        await _factory.IndexAsync();

        HttpResponseMessage someoneElse = await _client.SendAsync(HttpMethod.Get, $"/api/users/me/posts/{lost.Id}/matches", _finder);
        HttpResponseMessage missing = await _client.SendAsync(HttpMethod.Get, $"/api/users/me/posts/{Guid.NewGuid()}/matches", _loser);
        HttpResponseMessage guest = await _client.SendAsync(HttpMethod.Get, $"/api/users/me/posts/{lost.Id}/matches", token: null);

        Assert.Equal(HttpStatusCode.NotFound, someoneElse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guest.StatusCode);
    }

    private sealed class FewCandidatesFactory : AiApiFactory
    {
        protected override IReadOnlyDictionary<string, string> AiSettings =>
            new Dictionary<string, string>(base.AiSettings) { ["Ai:MaxCandidates"] = "2" };
    }
}
