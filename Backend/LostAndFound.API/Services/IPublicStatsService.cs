using LostAndFound.Api.Contracts.Stats;

namespace LostAndFound.Api.Services;

public interface IPublicStatsService
{
    Task<PublicStatsResponse> GetAsync(CancellationToken cancellationToken);
}
