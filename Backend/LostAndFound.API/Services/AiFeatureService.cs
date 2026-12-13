using LostAndFound.Api.Ai;
using LostAndFound.Api.Auth;
using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Ai;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Data;
using LostAndFound.Api.ErrorHandling;
using LostAndFound.Api.Images;
using LostAndFound.Api.Localization;
using LostAndFound.Api.Services.Posts;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

/// <summary>"Generate Description" on the report form and the "Smart Matches" page.</summary>
public sealed class AiFeatureService(
    AppDbContext db,
    ICurrentUser currentUser,
    IRequestLanguage requestLanguage,
    IImageProcessor imageProcessor,
    IAiClient ai,
    SmartMatcher matcher) : IAiFeatureService
{
    public const int MatchesShown = 5;
    private const string Unavailable = "The AI description is not available right now. Try again or write the description yourself.";

    /// <summary>
    /// The photo is checked and re-encoded first, exactly like a saved photo, so the AI service never
    /// receives metadata such as the GPS location. Nothing is stored.
    /// </summary>
    public async Task<DescriptionSuggestionResponse> DescribeAsync(DescribeImageRequest request, CancellationToken cancellationToken)
    {
        if (!ai.IsConfigured)
        {
            throw new ServiceUnavailableException(Unavailable);
        }

        ProcessedImage image = await imageProcessor.ProcessAsync(request.Image, nameof(DescribeImageRequest.Image), cancellationToken);

        AiDescription? suggestion;
        try
        {
            suggestion = await ai.DescribeAsync(image.Content, cancellationToken);
        }
        catch (AiUnavailableException)
        {
            throw new ServiceUnavailableException(Unavailable);
        }
        catch (AiRejectedException)
        {
            throw new RequestValidationException(nameof(DescribeImageRequest.Image), "The AI service could not read this image.");
        }

        if (suggestion is null || string.IsNullOrWhiteSpace(suggestion.Description))
        {
            throw new ServiceUnavailableException(Unavailable);
        }

        return new DescriptionSuggestionResponse(
            ToCategory(suggestion.Category),
            Limit(suggestion.Color, 50),
            Limit(suggestion.Brand, 50),
            Limit(suggestion.Description, 2000)!);
    }

    /// <summary>Someone else's or a deleted post is a 404, so other users' reports cannot be probed.</summary>
    public async Task<SmartMatchesResponse> GetMatchesForOwnPostAsync(Guid postId, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.Id;
        var post = await db.Posts
            .Where(p => p.Id == postId && p.OwnerId == userId && p.Visibility != PostVisibility.Deleted)
            .Select(p => new { p.Status, p.NeedsAiIndexing, Indexed = p.TextEmbedding != null })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Post not found.");

        if (!ai.IsConfigured)
        {
            return new SmartMatchesResponse(SmartMatchStatus.Unavailable, []);
        }

        if (post.Status == PostStatus.Resolved)
        {
            return new SmartMatchesResponse(SmartMatchStatus.Ready, []);
        }

        if (post.NeedsAiIndexing || !post.Indexed)
        {
            return new SmartMatchesResponse(SmartMatchStatus.Pending, []);
        }

        IReadOnlyList<AiMatch> matches;
        try
        {
            matches = await matcher.FindAsync(postId, MatchesShown, cancellationToken);
        }
        catch (AiUnavailableException)
        {
            return new SmartMatchesResponse(SmartMatchStatus.Unavailable, []);
        }

        var ids = matches.Select(m => m.Id).ToList();
        var summaries = await db.Posts
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.Visibility == PostVisibility.Visible && p.Status == PostStatus.Active)
            .Select(PostProjections.ToSummary(requestLanguage.Current))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return new SmartMatchesResponse(
            SmartMatchStatus.Ready,
            matches.Where(m => summaries.ContainsKey(m.Id)).Select(m => new SmartMatchResponse(summaries[m.Id], Math.Round(m.Score, 4))).ToList());
    }

    /// <summary>Only an exact category name counts; "7" or "accessories" are not accepted.</summary>
    private static ItemCategory? ToCategory(string? name) =>
        name is not null && Enum.GetNames<ItemCategory>().Contains(name, StringComparer.Ordinal) ? Enum.Parse<ItemCategory>(name) : null;

    private static string? Limit(string? value, int maxLength)
    {
        string? trimmed = OptionalText.Normalize(value);
        return trimmed is null || trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
