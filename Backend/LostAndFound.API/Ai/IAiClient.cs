namespace LostAndFound.Api.Ai;

/// <summary>Calls the Findly AI Service (see AI/README.md). It stores nothing; the API keeps the vectors.</summary>
public interface IAiClient
{
    /// <summary>False when Ai:ServiceUrl is not set. Every call then throws <see cref="AiUnavailableException"/>.</summary>
    bool IsConfigured { get; }

    /// <summary>A normalized vector of <see cref="AiVectors.ImageDimensions"/> numbers.</summary>
    /// <exception cref="AiRejectedException">The service could not read the image.</exception>
    Task<float[]> EmbedImageAsync(byte[] image, CancellationToken cancellationToken);

    /// <summary>A normalized vector of <see cref="AiVectors.TextDimensions"/> numbers.</summary>
    Task<float[]> EmbedTextAsync(string text, CancellationToken cancellationToken);

    /// <summary>A suggested description of the item in the photo, or null when the model could not produce one.</summary>
    Task<AiDescription?> DescribeAsync(byte[] image, CancellationToken cancellationToken);

    /// <summary>Candidates the service considers a match for the query, best first.</summary>
    Task<IReadOnlyList<AiMatch>> MatchAsync(AiReport query, IReadOnlyList<AiReport> candidates, int topK, CancellationToken cancellationToken);
}

/// <summary>The AI's suggestion. Category is one of the item categories or null; the user checks every field.</summary>
public sealed record AiDescription(string? Category, string? Color, string? Brand, string Description);

/// <summary>A report as Smart Match sees it. Location is the campus location id, so it does not depend on the language.</summary>
public sealed record AiReport(Guid Id, string Category, int CampusLocationId, IReadOnlyList<float[]> ImageVectors, float[] TextVector);

public sealed record AiMatch(Guid Id, double Score);

/// <summary>The service is not configured, cannot be reached, timed out, or failed.</summary>
public sealed class AiUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The service refused this particular input (HTTP 4xx), so retrying it will not help.</summary>
public sealed class AiRejectedException(string message) : Exception(message);
