using System.Runtime.InteropServices;
using LostAndFound.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LostAndFound.Api.Ai;

/// <summary>
/// Search by meaning: compares the search text's AI vector with each report's stored text vector,
/// so "محفظة" finds a report that says "wallet". Browse still runs its normal word search too.
/// </summary>
public sealed class SemanticSearch(IAiClient ai, IOptions<AiOptions> options)
{
    /// <summary>The most reports added to a search by meaning, best first.</summary>
    public const int MaxResults = 500;

    /// <summary>
    /// Ids of the given reports whose meaning is close to the search, or null when the AI service is off
    /// or did not answer in time (then only the normal word search is used).
    /// </summary>
    public async Task<IReadOnlyCollection<Guid>?> FindAsync(IQueryable<Post> posts, string? search, CancellationToken cancellationToken)
    {
        if (!ai.IsConfigured || string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        float[] query;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.SearchTimeoutSeconds));
            try
            {
                query = await ai.EmbedTextAsync(search.Trim(), timeout.Token);
            }
            catch (Exception exception) when (exception is AiUnavailableException or AiRejectedException
                || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                return null;
            }
        }

        var rows = await posts
            .Where(p => p.TextEmbedding != null)
            .Select(p => new { p.Id, p.TextEmbedding })
            .ToListAsync(cancellationToken);

        double threshold = options.Value.SearchThreshold;
        return rows
            .Select(row => (row.Id, Score: AiVectors.Similarity(query, MemoryMarshal.Cast<byte, float>(row.TextEmbedding))))
            .Where(row => row.Score >= threshold)
            .OrderByDescending(row => row.Score)
            .Take(MaxResults)
            .Select(row => row.Id)
            .ToList();
    }
}
