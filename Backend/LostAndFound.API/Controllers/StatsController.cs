using LostAndFound.Api.Contracts.Stats;
using LostAndFound.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/stats")]
[Produces("application/json")]
public sealed class StatsController(IPublicStatsService publicStatsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PublicStatsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicStatsResponse>> Get(CancellationToken cancellationToken)
    {
        return Ok(await publicStatsService.GetAsync(cancellationToken));
    }
}
