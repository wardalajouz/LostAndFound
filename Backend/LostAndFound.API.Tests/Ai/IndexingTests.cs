using LostAndFound.Api.Ai;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Data.Entities;
using LostAndFound.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>Reports get their AI vectors in the background, and creating a report never depends on the AI service.</summary>
public sealed class IndexingTests : IAsyncLifetime
{
    private readonly AiApiFactory _factory = new();
    private HttpClient _client = null!;
    private string _token = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        _token = await _client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<Post> LoadAsync(Guid id)
    {
        Post post = null!;
        await _factory.WithDbAsync(async db => post = await db.Posts.AsNoTracking().Include(p => p.Images).SingleAsync(p => p.Id == id));
        return post;
    }

    [Fact]
    public async Task New_report_is_waiting_then_gets_its_image_and_text_vectors()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body(
            itemName: "Brown wallet", color: "Brown", description: "Leather wallet with a black band"));
        await _client.UploadPostImagesOkAsync(created.Id, _token,
            ImageApi.Jpeg(TestImages.Jpeg(color: TestImages.Red)), ImageApi.Jpeg(TestImages.Jpeg(color: TestImages.Blue)));
        Post before = await LoadAsync(created.Id);

        int handled = await _factory.IndexAsync();
        Post after = await LoadAsync(created.Id);

        Assert.True(before.NeedsAiIndexing);
        Assert.Null(before.TextEmbedding);
        Assert.Equal(1, handled);
        Assert.False(after.NeedsAiIndexing);
        Assert.Equal(AiVectors.TextDimensions * 4, after.TextEmbedding!.Length);
        Assert.All(after.Images, image => Assert.Equal(AiVectors.ImageDimensions * 4, image.Embedding!.Length));
        Assert.Equal(["Brown wallet. Brown. Leather wallet with a black band"], _factory.Ai.TextsEmbedded);
        Assert.Equal(2, _factory.Ai.ImagesEmbedded.Count);
        Assert.All(_factory.Ai.ImagesEmbedded, image => Assert.True(TestImages.IsWebp(image)));
    }

    [Fact]
    public async Task Stored_vector_round_trips_exactly()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body(itemName: "Blue umbrella"));
        await _factory.IndexAsync();

        Post post = await LoadAsync(created.Id);

        Assert.Equal(FakeAiClient.TextVector(AiIndexer.TextFor(post)), AiVectors.FromBytes(post.TextEmbedding!));
    }

    [Fact]
    public async Task Ai_service_down_keeps_the_report_waiting_and_it_is_indexed_later()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body());
        _factory.Ai.Available = false;

        await Assert.ThrowsAsync<AiUnavailableException>(() => _factory.IndexAsync());
        Post waiting = await LoadAsync(created.Id);
        _factory.Ai.Available = true;
        await _factory.IndexAsync();
        Post done = await LoadAsync(created.Id);

        Assert.True(waiting.NeedsAiIndexing);
        Assert.Null(waiting.TextEmbedding);
        Assert.False(done.NeedsAiIndexing);
        Assert.NotNull(done.TextEmbedding);
    }

    [Fact]
    public async Task Creating_a_report_works_while_the_ai_service_is_down()
    {
        _factory.Ai.Available = false;

        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body());

        Assert.Equal("Samsung Galaxy S23", created.ItemName);
    }

    [Fact]
    public async Task Editing_refreshes_the_text_but_keeps_existing_image_vectors()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body());
        await _client.UploadPostImagesOkAsync(created.Id, _token, ImageApi.Jpeg());
        await _factory.IndexAsync();

        var update = PostApi.UpdateBody(PostApi.Body(itemName: "Galaxy S24"));
        (await _client.SendAsync(HttpMethod.Put, $"/api/posts/{created.Id}", _token, update)).EnsureSuccessStatusCode();
        Post edited = await LoadAsync(created.Id);
        await _factory.IndexAsync();

        Assert.True(edited.NeedsAiIndexing);
        Assert.Single(_factory.Ai.ImagesEmbedded);
        Assert.Equal(2, _factory.Ai.TextsEmbedded.Count);
        Assert.StartsWith("Galaxy S24.", _factory.Ai.TextsEmbedded.Last());
    }

    [Fact]
    public async Task Adding_and_removing_photos_marks_the_report_again()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body());
        await _factory.IndexAsync();

        var images = await _client.UploadPostImagesOkAsync(created.Id, _token, ImageApi.Jpeg());
        bool afterUpload = (await LoadAsync(created.Id)).NeedsAiIndexing;
        await _factory.IndexAsync();
        (await _client.SendAsync(HttpMethod.Delete, $"/api/posts/{created.Id}/images/{images[0].Id}", _token)).EnsureSuccessStatusCode();
        bool afterDelete = (await LoadAsync(created.Id)).NeedsAiIndexing;

        Assert.True(afterUpload);
        Assert.True(afterDelete);
        Assert.Single(_factory.Ai.ImagesEmbedded);
    }

    [Fact]
    public async Task A_change_made_while_indexing_is_indexed_again()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body(itemName: "Old name"));
        var update = PostApi.UpdateBody(PostApi.Body(itemName: "New name"));
        _factory.Ai.DuringEmbedText = async () =>
        {
            _factory.Ai.DuringEmbedText = null;
            (await _client.SendAsync(HttpMethod.Put, $"/api/posts/{created.Id}", _token, update)).EnsureSuccessStatusCode();
        };

        await _factory.IndexAsync();
        Post afterFirst = await LoadAsync(created.Id);
        await _factory.IndexAsync();
        Post afterSecond = await LoadAsync(created.Id);

        Assert.True(afterFirst.NeedsAiIndexing);
        Assert.Equal("New name", afterFirst.ItemName);
        Assert.False(afterSecond.NeedsAiIndexing);
        Assert.StartsWith("New name.", _factory.Ai.TextsEmbedded.Last());
        Assert.Equal(FakeAiClient.TextVector(AiIndexer.TextFor(afterSecond)), AiVectors.FromBytes(afterSecond.TextEmbedding!));
    }

    [Fact]
    public async Task An_image_the_ai_refuses_is_left_out_and_the_report_still_finishes()
    {
        PostResponse created = await _client.CreatePostAsync(_token, PostApi.Body());
        await _client.UploadPostImagesOkAsync(created.Id, _token, ImageApi.Jpeg());
        _factory.Ai.RejectImages = true;

        await _factory.IndexAsync();
        Post post = await LoadAsync(created.Id);

        Assert.False(post.NeedsAiIndexing);
        Assert.NotNull(post.TextEmbedding);
        Assert.Null(Assert.Single(post.Images).Embedding);
        Assert.NotEmpty(_factory.Logs.WithEventId(2012));
    }

    [Fact]
    public async Task Nothing_happens_when_ai_is_not_configured()
    {
        _factory.Ai.IsConfigured = false;
        await _client.CreatePostAsync(_token, PostApi.Body());

        Assert.Equal(0, await _factory.IndexAsync());
        Assert.Empty(_factory.Ai.TextsEmbedded);
    }

    [Fact]
    public async Task The_background_worker_indexes_new_reports_by_itself()
    {
        await using var factory = new WorkerFactory();
        HttpClient client = factory.CreateClient();
        string token = await client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());

        PostResponse created = await client.CreatePostAsync(token, PostApi.Body());
        bool indexed = false;
        for (int i = 0; i < 50 && !indexed; i++)
        {
            await Task.Delay(100);
            await factory.WithDbAsync(async db => indexed = await db.Posts.AnyAsync(p => p.Id == created.Id && !p.NeedsAiIndexing && p.TextEmbedding != null));
        }

        Assert.True(indexed, string.Join("\n", factory.Logs.Entries.Where(e => e.Exception is not null).Select(e => e.Message + " " + e.Exception)));
    }

    /// <summary>The background worker on, checking every second.</summary>
    private sealed class WorkerFactory() : AiApiFactory(TestDatabase.CreateForConcurrentUse())
    {
        protected override IReadOnlyDictionary<string, string> AiSettings =>
            new Dictionary<string, string>(base.AiSettings) { ["Ai:IndexingEnabled"] = "true", ["Ai:IndexingIntervalSeconds"] = "1" };
    }
}
