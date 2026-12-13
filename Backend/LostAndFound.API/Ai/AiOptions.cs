using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.Ai;

/// <summary>
/// Bound from the "Ai" section. Without <see cref="ServiceUrl"/> the AI features are switched off
/// and the rest of the site works as before.
/// </summary>
public sealed class AiOptions : IValidatableObject
{
    public const string SectionName = "Ai";

    /// <summary>Base address of the Findly AI Service, for example the Colab tunnel URL. Empty switches AI off.</summary>
    public string? ServiceUrl { get; init; }

    /// <summary>Sent as X-API-Key. Keep it in user secrets, never in appsettings.json.</summary>
    public string? ApiKey { get; init; }

    /// <summary>The first request after the service starts, and image descriptions, take several seconds.</summary>
    [Range(5, 600)]
    public int TimeoutSeconds { get; init; } = 120;

    /// <summary>Browse waits at most this long for the search text's vector, then falls back to plain search.</summary>
    [Range(1, 60)]
    public int SearchTimeoutSeconds { get; init; } = 8;

    /// <summary>
    /// Smallest similarity between the search text and a report for the report to count as a match.
    /// A starting value: recalibrate with real reports.
    /// </summary>
    [Range(0.0, 1.0)]
    public double SearchThreshold { get; init; } = 0.55;

    /// <summary>Most recent candidate reports sent to Smart Match. The AI Service accepts at most 200.</summary>
    [Range(1, 200)]
    public int MaxCandidates { get; init; } = 100;

    /// <summary>Turns the background indexing off, for tests that run it step by step.</summary>
    public bool IndexingEnabled { get; init; } = true;

    /// <summary>How often the background indexing looks for new or changed reports.</summary>
    [Range(1, 3600)]
    public int IndexingIntervalSeconds { get; init; } = 5;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ServiceUrl);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsConfigured)
        {
            yield break;
        }

        if (!Uri.TryCreate(ServiceUrl, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            yield return new ValidationResult("Ai:ServiceUrl must be an http or https address.", [nameof(ServiceUrl)]);
        }

        if (string.IsNullOrWhiteSpace(ApiKey) || ApiKey.Length < 16)
        {
            yield return new ValidationResult("Ai:ApiKey must be set (at least 16 characters) when Ai:ServiceUrl is set.", [nameof(ApiKey)]);
        }
    }
}
