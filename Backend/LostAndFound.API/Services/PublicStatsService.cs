using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Contracts.Stats;
using LostAndFound.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

/// <summary>A resolved post is counted as an item returned to its owner.</summary>
public sealed class PublicStatsService(AppDbContext db) : IPublicStatsService
{
    public async Task<PublicStatsResponse> GetAsync(CancellationToken cancellationToken)
    {
        var totals = await db.Posts
            .AsNoTracking()
            .Where(post => post.Visibility == PostVisibility.Visible)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Returned = group.Count(post => post.Status == PostStatus.Resolved)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new PublicStatsResponse(totals?.Total ?? 0, totals?.Returned ?? 0);
    }
}
