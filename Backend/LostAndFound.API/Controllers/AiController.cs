using LostAndFound.Api.Contracts.Ai;
using LostAndFound.Api.Images;
using LostAndFound.Api.Security;
using LostAndFound.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

[ApiController]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class AiController(IAiFeatureService aiFeatureService) : ControllerBase
{
    /// <summary>"Generate Description": suggests category, color, brand and description from a photo. Nothing is saved.</summary>
    [HttpPost("api/ai/describe")]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(RateLimitPolicies.Ai)]
    [RequestSizeLimit(ImageLimits.AvatarRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImageLimits.AvatarRequestBytes)]
    [ProducesResponseType<DescriptionSuggestionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DescriptionSuggestionResponse>> Describe(
        [FromForm] DescribeImageRequest request, CancellationToken cancellationToken)
    {
        return Ok(await aiFeatureService.DescribeAsync(request, cancellationToken));
    }

    /// <summary>"Smart Matches" for one of the user's own reports, best first.</summary>
    [HttpGet("api/users/me/posts/{id:guid}/matches")]
    [ProducesResponseType<SmartMatchesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SmartMatchesResponse>> GetMatches(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await aiFeatureService.GetMatchesForOwnPostAsync(id, cancellationToken));
    }
}
