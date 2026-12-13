using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Data;
using LostAndFound.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LostAndFound.Api.Ai;

/// <summary>
/// Finds reports that may be the same item. The API picks the candidates (see <see cref="Candidates"/>);
/// the AI Service scores them with its own weights and thresholds.
/// </summary>
public sealed class SmartMatcher(AppDbContext db, IAiClient ai, IOptions<AiOptions> options)
{
    /// <summary>
    /// Best matches first. Empty when the post has not been indexed yet.
    /// </summary>
    /// <exception cref="AiUnavailableException">The AI service could not be reached.</exception>
    public async Task<IReadOnlyList<AiMatch>> FindAsync(Guid postId, int topK, CancellationToken cancellationToken)
    {
        ReportRow? row = await db.Posts
            .AsNoTracking()
            .Where(p => p.Id == postId && p.TextEmbedding != null)
            .Select(ToReportRow)
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return [];
        }

        MatchKey key = await db.Posts
            .Where(p => p.Id == postId)
            .Select(p => new MatchKey(p.Type, p.Category, p.OwnerId, p.DateOccurred))
            .FirstAsync(cancellationToken);

        List<AiReport> candidates = (await CandidateRows(key).ToListAsync(cancellationToken)).Select(ToReport).ToList();

        return candidates.Count == 0 ? [] : await ai.MatchAsync(ToReport(row), candidates, topK, cancellationToken);
    }

    /// <summary>
    /// Reports that could be the same item: the opposite type, still active and public, the same category,
    /// someone else's, already indexed, and with sensible dates (an item is found on or after the day it was lost).
    /// </summary>
    /// <summary>The newest <see cref="AiOptions.MaxCandidates"/> candidates with their vectors.</summary>
    internal IQueryable<ReportRow> CandidateRows(MatchKey key) => Candidates(key)
        .OrderByDescending(p => p.CreatedAt)
        .ThenByDescending(p => p.Id)
        .Take(options.Value.MaxCandidates)
        .Select(ToReportRow);

    private IQueryable<Post> Candidates(MatchKey post)
    {
        PostType otherType = post.Type == PostType.Lost ? PostType.Found : PostType.Lost;
        IQueryable<Post> candidates = db.Posts.AsNoTracking().Where(c =>
            c.Type == otherType
            && c.Status == PostStatus.Active
            && c.Visibility == PostVisibility.Visible
            && c.Category == post.Category
            && c.OwnerId != post.OwnerId
            && c.Owner.DeletedAt == null
            && c.TextEmbedding != null);

        DateOnly date = post.DateOccurred;
        return post.Type == PostType.Lost
            ? candidates.Where(found => found.DateOccurred >= date)
            : candidates.Where(lost => lost.DateOccurred <= date);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Post, ReportRow>> ToReportRow = p => new ReportRow(
        p.Id, p.Category, p.CampusLocationId, p.TextEmbedding!,
        p.Images.Where(i => i.Embedding != null).OrderBy(i => i.SortOrder).Select(i => i.Embedding!).ToList());

    private static AiReport ToReport(ReportRow row) => new(
        row.Id, row.Category.ToString(), row.CampusLocationId,
        row.ImageEmbeddings.Select(AiVectors.FromBytes).ToList(), AiVectors.FromBytes(row.TextEmbedding));

    internal sealed record MatchKey(PostType Type, ItemCategory Category, Guid OwnerId, DateOnly DateOccurred);

    internal sealed record ReportRow(Guid Id, ItemCategory Category, int CampusLocationId, byte[] TextEmbedding, List<byte[]> ImageEmbeddings);
}
