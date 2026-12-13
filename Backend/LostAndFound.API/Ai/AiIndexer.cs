using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Data;
using LostAndFound.Api.Data.Entities;
using LostAndFound.Api.Logging;
using LostAndFound.Api.Notifications;
using LostAndFound.Api.Storage;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Ai;

/// <summary>
/// Brings new and changed reports up to date: stores the AI vectors of their photos and text, then
/// tells both owners about possible matches. Runs in the background (see <see cref="AiIndexingWorker"/>),
/// so creating a report never waits for, or fails because of, the AI service.
/// </summary>
public sealed class AiIndexer(
    AppDbContext db,
    IAiClient ai,
    IFileStorage storage,
    SmartMatcher matcher,
    INotifier notifier,
    TimeProvider timeProvider,
    ILogger<AiIndexer> logger)
{
    public const int MatchesNotified = 3;

    /// <summary>Indexes up to <paramref name="batchSize"/> waiting reports, oldest change first. Returns how many it handled.</summary>
    /// <exception cref="AiUnavailableException">The AI service could not be reached; the remaining reports stay waiting.</exception>
    public async Task<int> IndexPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        if (!ai.IsConfigured)
        {
            return 0;
        }

        var waiting = await db.Posts
            .Where(p => p.NeedsAiIndexing)
            .OrderBy(p => p.UpdatedAt)
            .ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.UpdatedAt })
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        foreach (var post in waiting)
        {
            await IndexAsync(post.Id, post.UpdatedAt, cancellationToken);
        }

        return waiting.Count;
    }

    private async Task IndexAsync(Guid postId, DateTimeOffset seenUpdatedAt, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        Post post = await db.Posts.Include(p => p.Images).FirstAsync(p => p.Id == postId, cancellationToken);

        foreach (PostImage image in post.Images.Where(i => i.Embedding is null))
        {
            image.Embedding = await EmbedImageAsync(post.Id, image, cancellationToken);
        }

        post.TextEmbedding = AiVectors.ToBytes(await ai.EmbedTextAsync(TextFor(post), cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        if (post.Visibility == PostVisibility.Visible && post.Status == PostStatus.Active)
        {
            await NotifyMatchesAsync(post, cancellationToken);
        }

        // Only marked done if the report did not change while it was being indexed; otherwise it is indexed again.
        await db.SaveChangesAsync(cancellationToken);
        await db.Posts
            .Where(p => p.Id == postId && p.UpdatedAt == seenUpdatedAt)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.NeedsAiIndexing, false), cancellationToken);
    }

    /// <summary>What the AI compares: item name, color and description (the AI Service's guidance; the date is left out).</summary>
    public static string TextFor(Post post) => $"{post.ItemName}. {post.Color}. {post.Description}";

    private async Task<byte[]?> EmbedImageAsync(Guid postId, PostImage image, CancellationToken cancellationToken)
    {
        try
        {
            byte[] content = await storage.ReadAsync(image.StorageKey, cancellationToken);
            return AiVectors.ToBytes(await ai.EmbedImageAsync(content, cancellationToken));
        }
        catch (Exception exception) when (exception is AiRejectedException or FileNotFoundException or DirectoryNotFoundException)
        {
            logger.AiImageRejected(postId, image.Id);
            return null;
        }
    }

    private async Task NotifyMatchesAsync(Post post, CancellationToken cancellationToken)
    {
        IReadOnlyList<AiMatch> matches = await matcher.FindAsync(post.Id, MatchesNotified, cancellationToken);
        if (matches.Count == 0)
        {
            return;
        }

        var matchIds = matches.Select(m => m.Id).ToList();
        var owners = await db.Posts
            .Where(p => matchIds.Contains(p.Id))
            .Select(p => new { p.Id, p.OwnerId })
            .ToDictionaryAsync(p => p.Id, p => p.OwnerId, cancellationToken);

        DateTimeOffset now = timeProvider.GetUtcNow();
        foreach (AiMatch match in matches.Where(m => owners.ContainsKey(m.Id)))
        {
            await notifier.NotifyPossibleMatchAsync(post.OwnerId, match.Id, now, cancellationToken);
            await notifier.NotifyPossibleMatchAsync(owners[match.Id], post.Id, now, cancellationToken);
        }
    }
}

/// <summary>Runs <see cref="AiIndexer"/> every few seconds while the AI service is configured.</summary>
public sealed class AiIndexingWorker(
    IServiceScopeFactory scopes,
    Microsoft.Extensions.Options.IOptions<AiOptions> options,
    TimeProvider timeProvider,
    ILogger<AiIndexingWorker> logger) : BackgroundService
{
    private const int BatchSize = 10;
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        AiOptions settings = options.Value;
        if (!settings.IsConfigured || !settings.IndexingEnabled)
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(settings.IndexingIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan wait = interval;
            try
            {
                await using AsyncServiceScope scope = scopes.CreateAsyncScope();
                int handled = await scope.ServiceProvider.GetRequiredService<AiIndexer>().IndexPendingAsync(BatchSize, stoppingToken);
                if (handled == BatchSize)
                {
                    wait = TimeSpan.Zero;
                }
            }
            catch (AiUnavailableException)
            {
                wait = RetryAfterFailure > interval ? RetryAfterFailure : interval;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.AiIndexingFailed(exception);
                wait = RetryAfterFailure;
            }

            try
            {
                await Task.Delay(wait, timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
