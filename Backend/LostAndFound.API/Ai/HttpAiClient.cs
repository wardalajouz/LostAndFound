using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LostAndFound.Api.Logging;

namespace LostAndFound.Api.Ai;

/// <summary>
/// HTTP client for the Findly AI Service. Every failure becomes <see cref="AiUnavailableException"/>
/// (or <see cref="AiRejectedException"/> for input the service refused), so callers handle one kind of error.
/// Answers are checked before use: a vector of the wrong size is treated as a failure.
/// </summary>
public sealed class HttpAiClient(HttpClient http, ILogger<HttpAiClient> logger) : IAiClient
{
    public const string ApiKeyHeader = "X-API-Key";

    public bool IsConfigured => true;

    public async Task<float[]> EmbedImageAsync(byte[] image, CancellationToken cancellationToken)
    {
        VectorResponse response = await SendAsync<VectorResponse>("embed/image", ImageForm(image), cancellationToken);
        return CheckVector(response.Vector, AiVectors.ImageDimensions, "embed/image");
    }

    public async Task<float[]> EmbedTextAsync(string text, CancellationToken cancellationToken)
    {
        VectorResponse response = await SendAsync<VectorResponse>("embed/text", JsonContent.Create(new { text }), cancellationToken);
        return CheckVector(response.Vector, AiVectors.TextDimensions, "embed/text");
    }

    public async Task<AiDescription?> DescribeAsync(byte[] image, CancellationToken cancellationToken)
    {
        try
        {
            DescriptionResponse response = await SendAsync<DescriptionResponse>("describe", ImageForm(image), cancellationToken);
            return string.IsNullOrWhiteSpace(response.Description)
                ? null
                : new AiDescription(response.Category, response.Color, response.Brand, response.Description);
        }
        catch (DescriptionUnavailableException)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<AiMatch>> MatchAsync(
        AiReport query, IReadOnlyList<AiReport> candidates, int topK, CancellationToken cancellationToken)
    {
        var body = new MatchRequest(ToWire(query), candidates.Select(ToWire).ToList(), topK);
        MatchResponse response = await SendAsync<MatchResponse>("match", JsonContent.Create(body), cancellationToken);

        var known = candidates.Select(c => c.Id).ToHashSet();
        var matches = new List<AiMatch>();
        foreach (WireMatch match in response.Matches ?? [])
        {
            // Only ids that were sent are accepted, so a faulty answer cannot point at another report.
            if (Guid.TryParse(match.Id, out Guid id) && known.Contains(id) && double.IsFinite(match.Score))
            {
                matches.Add(new AiMatch(id, match.Score));
            }
        }

        return matches;
    }

    private async Task<T> SendAsync<T>(string path, HttpContent content, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsync(path, content, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw Unavailable(path, exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw Unavailable(path, exception);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable && path == "describe")
            {
                throw new DescriptionUnavailableException();
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.AiServiceRejectedKey();
                throw new AiUnavailableException("The AI service refused the API key.");
            }

            if ((int)response.StatusCode is >= 400 and < 500)
            {
                throw new AiRejectedException($"The AI service refused the request to {path} ({(int)response.StatusCode}).");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw Unavailable(path, null, (int)response.StatusCode);
            }

            try
            {
                return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                    ?? throw new AiUnavailableException($"The AI service sent an empty answer to {path}.");
            }
            catch (System.Text.Json.JsonException exception)
            {
                throw Unavailable(path, exception);
            }
        }
    }

    private AiUnavailableException Unavailable(string path, Exception? exception, int? status = null)
    {
        logger.AiServiceCallFailed(exception, path, status);
        return new AiUnavailableException($"The AI service could not answer {path}.", exception);
    }

    private float[] CheckVector(float[]? vector, int dimensions, string path) =>
        AiVectors.IsValid(vector, dimensions) ? vector! : throw Unavailable(path, null);

    private static MultipartFormDataContent ImageForm(byte[] image)
    {
        var part = new ByteArrayContent(image);
        part.Headers.ContentType = new MediaTypeHeaderValue("image/webp");
        return new MultipartFormDataContent { { part, "file", "image.webp" } };
    }

    private static WireReport ToWire(AiReport report) => new(
        report.Id.ToString(), report.Category, report.CampusLocationId.ToString(System.Globalization.CultureInfo.InvariantCulture),
        report.ImageVectors, report.TextVector);

    private sealed class DescriptionUnavailableException : Exception;

    private sealed record VectorResponse([property: JsonPropertyName("vector")] float[]? Vector);

    private sealed record DescriptionResponse(
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("color")] string? Color,
        [property: JsonPropertyName("brand")] string? Brand,
        [property: JsonPropertyName("description")] string? Description);

    private sealed record WireReport(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("location")] string Location,
        [property: JsonPropertyName("image_vectors")] IReadOnlyList<float[]> ImageVectors,
        [property: JsonPropertyName("text_vector")] float[] TextVector);

    private sealed record MatchRequest(
        [property: JsonPropertyName("query")] WireReport Query,
        [property: JsonPropertyName("candidates")] IReadOnlyList<WireReport> Candidates,
        [property: JsonPropertyName("top_k")] int TopK);

    private sealed record MatchResponse([property: JsonPropertyName("matches")] IReadOnlyList<WireMatch>? Matches);

    private sealed record WireMatch([property: JsonPropertyName("id")] string? Id, [property: JsonPropertyName("score")] double Score);
}

/// <summary>Used when Ai:ServiceUrl is not set.</summary>
public sealed class DisabledAiClient : IAiClient
{
    public bool IsConfigured => false;

    public Task<float[]> EmbedImageAsync(byte[] image, CancellationToken cancellationToken) => throw Off();

    public Task<float[]> EmbedTextAsync(string text, CancellationToken cancellationToken) => throw Off();

    public Task<AiDescription?> DescribeAsync(byte[] image, CancellationToken cancellationToken) => throw Off();

    public Task<IReadOnlyList<AiMatch>> MatchAsync(AiReport query, IReadOnlyList<AiReport> candidates, int topK, CancellationToken cancellationToken) =>
        throw Off();

    private static AiUnavailableException Off() => new("The AI service is not configured.");
}
