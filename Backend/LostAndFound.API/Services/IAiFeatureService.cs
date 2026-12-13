using LostAndFound.Api.Contracts.Ai;

namespace LostAndFound.Api.Services;

public interface IAiFeatureService
{
    Task<DescriptionSuggestionResponse> DescribeAsync(DescribeImageRequest request, CancellationToken cancellationToken);

    Task<SmartMatchesResponse> GetMatchesForOwnPostAsync(Guid postId, CancellationToken cancellationToken);
}
