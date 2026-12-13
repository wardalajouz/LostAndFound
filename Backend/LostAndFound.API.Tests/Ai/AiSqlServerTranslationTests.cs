using LostAndFound.Api.Ai;
using LostAndFound.Api.Auth;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Contracts.Profile;
using LostAndFound.Api.Data;
using LostAndFound.Api.Images;
using LostAndFound.Api.Notifications;
using LostAndFound.Api.Services;
using LostAndFound.Api.Storage;
using LostAndFound.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>The AI queries run through the SQL Server provider, so one SQL Server cannot translate fails here.</summary>
public sealed class AiSqlServerTranslationTests : IDisposable
{
    private readonly SqlServerDryRunInterceptor _interceptor = new();
    private readonly AppDbContext _db;
    private readonly FakeAiClient _ai = new();
    private readonly IOptions<AiOptions> _options = Options.Create(new AiOptions { ServiceUrl = "https://ai.findly.test", ApiKey = "test-ai-key-0123456789" });

    public AiSqlServerTranslationTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=dry-run;Database=Findly;TrustServerCertificate=True")
            .AddInterceptors(_interceptor)
            .Options);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Candidate_query_translates()
    {
        var matcher = new SmartMatcher(_db, _ai, _options);

        string sql = matcher.CandidateRows(new SmartMatcher.MatchKey(PostType.Lost, ItemCategory.Bags, Guid.NewGuid(), new DateOnly(2026, 11, 1))).ToQueryString();

        Assert.Contains("[TextEmbedding] IS NOT NULL", sql);
        Assert.Contains("[DeletedAt] IS NULL", sql);
        Assert.Contains("[Embedding] IS NOT NULL", sql);
        Assert.Contains("TOP", sql);
    }

    [Fact]
    public async Task Matcher_and_indexer_queries_translate()
    {
        var matcher = new SmartMatcher(_db, _ai, _options);
        var indexer = new AiIndexer(_db, _ai, new NoStorage(), matcher, new DatabaseNotifier(_db), TimeProvider.System, NullLogger<AiIndexer>.Instance);

        Assert.Empty(await matcher.FindAsync(Guid.NewGuid(), 3, CancellationToken.None));
        Assert.Equal(0, await indexer.IndexPendingAsync(10, CancellationToken.None));

        Assert.Contains(_interceptor.Commands, sql => sql.Contains("[NeedsAiIndexing] = CAST(1 AS bit)"));
    }

    [Fact]
    public async Task Possible_match_notification_check_translates()
    {
        await new DatabaseNotifier(_db).NotifyPossibleMatchAsync(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Contains(_interceptor.Commands, sql => sql.Contains("[NotifyOnSimilarItem]"));
        Assert.Contains(_interceptor.Commands, sql => sql.Contains("EXISTS"));
    }

    [Fact]
    public async Task Browse_with_meaning_matches_translates()
    {
        var search = new SemanticSearch(_ai, _options);
        var service = new PostService(_db, new FixedCurrentUser(Guid.NewGuid()), new FixedRequestLanguage(PreferredLanguage.English),
            new DatabaseNotifier(_db), search, TimeProvider.System);

        await service.BrowseAsync(new BrowsePostsQuery { Search = "wallet", Type = PostType.Found }, CancellationToken.None);

        Assert.Contains(_interceptor.Commands, sql => sql.Contains("[TextEmbedding]"));
        Assert.Contains(_interceptor.Commands, sql => sql.Contains("LIKE"));
    }

    [Fact]
    public void The_largest_meaning_match_list_stays_under_the_sql_server_parameter_limit()
    {
        IQueryable<LostAndFound.Api.Data.Entities.Post> posts = _db.Posts.Where(p => p.Type == PostType.Found);
        IReadOnlyCollection<Guid> ids = Enumerable.Range(0, SemanticSearch.MaxResults).Select(_ => Guid.NewGuid()).ToList();

        string sql = LostAndFound.Api.Services.Posts.PostQueryExtensions.MatchingSearch(posts, "wallet", ids).ToQueryString();

        // EF Core sends each id as its own parameter; SQL Server allows at most 2100 per query.
        int parameters = sql.Split("DECLARE @").Length - 1;
        Assert.Contains("[p].[Id] IN (", sql);
        Assert.InRange(parameters, SemanticSearch.MaxResults, 2000);
    }

    [Fact]
    public async Task Smart_matches_page_query_translates()
    {
        var service = new AiFeatureService(_db, new FixedCurrentUser(Guid.NewGuid()), new FixedRequestLanguage(PreferredLanguage.English),
            new SkiaImageProcessor(), _ai, new SmartMatcher(_db, _ai, _options));

        await Assert.ThrowsAsync<LostAndFound.Api.ErrorHandling.NotFoundException>(
            () => service.GetMatchesForOwnPostAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("[OwnerId]", Assert.Single(_interceptor.Commands));
    }

    private sealed class NoStorage : IFileStorage
    {
        public Task<string> SaveAsync(string folder, byte[] content, string extension, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<byte[]> ReadAsync(string key, CancellationToken cancellationToken) => throw new FileNotFoundException(key);

        public Task DeleteAsync(string key, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
