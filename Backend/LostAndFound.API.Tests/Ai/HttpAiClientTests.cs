using System.Net;
using System.Text;
using System.Text.Json;
using LostAndFound.Api.Ai;
using LostAndFound.Api.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>The HTTP contract with the AI Service (AI/README.md), checked with a stub server.</summary>
public sealed class HttpAiClientTests
{
    private readonly StubHandler _handler = new();

    private HttpAiClient Client(string baseUrl = "https://ai.findly.test/")
    {
        var http = new HttpClient(_handler) { BaseAddress = new Uri(baseUrl) };
        http.DefaultRequestHeaders.Add(HttpAiClient.ApiKeyHeader, "secret-key-0123456789");
        return new HttpAiClient(http, NullLogger<HttpAiClient>.Instance);
    }

    private static string Vector(int dimensions, float value = 0.01f) =>
        JsonSerializer.Serialize(new { vector = Enumerable.Repeat(value, dimensions) });

    [Fact]
    public async Task Text_embedding_posts_json_with_the_api_key()
    {
        _handler.Respond(HttpStatusCode.OK, Vector(1024));

        float[] vector = await Client().EmbedTextAsync("محفظة بنية", CancellationToken.None);

        Assert.Equal(1024, vector.Length);
        Assert.Equal("https://ai.findly.test/embed/text", _handler.LastUri!.ToString());
        Assert.Equal("secret-key-0123456789", _handler.LastApiKey);
        Assert.Equal("محفظة بنية", JsonDocument.Parse(_handler.LastBody!).RootElement.GetProperty("text").GetString());
    }

    [Fact]
    public async Task A_path_in_the_service_url_is_kept()
    {
        _handler.Respond(HttpStatusCode.OK, Vector(1024));

        await Client("https://tunnel.findly.test/ai/").EmbedTextAsync("wallet", CancellationToken.None);

        Assert.Equal("https://tunnel.findly.test/ai/embed/text", _handler.LastUri!.ToString());
    }

    [Fact]
    public async Task Image_embedding_sends_the_image_as_the_file_field()
    {
        _handler.Respond(HttpStatusCode.OK, Vector(768));

        float[] vector = await Client().EmbedImageAsync([1, 2, 3], CancellationToken.None);

        Assert.Equal(768, vector.Length);
        Assert.Equal("https://ai.findly.test/embed/image", _handler.LastUri!.ToString());
        Assert.Contains("name=file", _handler.LastBody);
        Assert.Contains("Content-Type: image/webp", _handler.LastBody);
    }

    [Theory]
    [InlineData(767)]
    [InlineData(1024)]
    public async Task A_vector_of_the_wrong_size_is_a_failure(int dimensions)
    {
        _handler.Respond(HttpStatusCode.OK, Vector(dimensions));

        await Assert.ThrowsAsync<AiUnavailableException>(() => Client().EmbedImageAsync([1], CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task Server_errors_and_a_refused_key_mean_unavailable(HttpStatusCode status)
    {
        _handler.Respond(status, "{}");

        await Assert.ThrowsAsync<AiUnavailableException>(() => Client().EmbedTextAsync("wallet", CancellationToken.None));
    }

    [Fact]
    public async Task Input_the_service_refuses_is_rejected_not_unavailable()
    {
        _handler.Respond(HttpStatusCode.BadRequest, """{"detail":"Invalid image file"}""");

        await Assert.ThrowsAsync<AiRejectedException>(() => Client().EmbedImageAsync([1], CancellationToken.None));
    }

    [Fact]
    public async Task Network_failure_and_invalid_json_mean_unavailable()
    {
        _handler.Throw(new HttpRequestException("connection refused"));
        await Assert.ThrowsAsync<AiUnavailableException>(() => Client().EmbedTextAsync("wallet", CancellationToken.None));

        _handler.Respond(HttpStatusCode.OK, "<html>Cloudflare error</html>");
        await Assert.ThrowsAsync<AiUnavailableException>(() => Client().EmbedTextAsync("wallet", CancellationToken.None));
    }

    [Fact]
    public async Task A_timeout_means_unavailable()
    {
        _handler.Throw(new TaskCanceledException("timed out"));

        await Assert.ThrowsAsync<AiUnavailableException>(() => Client().EmbedTextAsync("wallet", CancellationToken.None));
    }

    [Fact]
    public async Task Describe_maps_the_suggestion()
    {
        _handler.Respond(HttpStatusCode.OK, """{"category":"Keys","color":"silver","brand":null,"description":"Two keys on a ring."}""");

        AiDescription? suggestion = await Client().DescribeAsync([1], CancellationToken.None);

        Assert.Equal(new AiDescription("Keys", "silver", null, "Two keys on a ring."), suggestion);
        Assert.Equal("https://ai.findly.test/describe", _handler.LastUri!.ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, """{"detail":"description_unavailable"}""")]
    [InlineData(HttpStatusCode.OK, """{"category":"Keys","description":"  "}""")]
    public async Task Describe_without_a_usable_answer_is_null(HttpStatusCode status, string body)
    {
        _handler.Respond(status, body);

        Assert.Null(await Client().DescribeAsync([1], CancellationToken.None));
    }

    [Fact]
    public async Task Match_sends_the_documented_shape_and_keeps_only_known_ids()
    {
        var query = new AiReport(Guid.NewGuid(), "Bags", 16, [new float[768]], new float[1024]);
        var candidate = new AiReport(Guid.NewGuid(), "Bags", 17, [], new float[1024]);
        _handler.Respond(HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            matches = new object[]
            {
                new { id = candidate.Id.ToString(), score = 0.82, image_score = (double?)null, text_score = 0.9 },
                new { id = Guid.NewGuid().ToString(), score = 0.99, image_score = (double?)null, text_score = 0.99 },
                new { id = "not-a-guid", score = 0.5, image_score = (double?)null, text_score = 0.5 }
            }
        }));

        IReadOnlyList<AiMatch> matches = await Client().MatchAsync(query, [candidate], 3, CancellationToken.None);

        Assert.Equal([new AiMatch(candidate.Id, 0.82)], matches);
        JsonElement sent = JsonDocument.Parse(_handler.LastBody!).RootElement;
        Assert.Equal(3, sent.GetProperty("top_k").GetInt32());
        Assert.Equal(query.Id.ToString(), sent.GetProperty("query").GetProperty("id").GetString());
        Assert.Equal("Bags", sent.GetProperty("query").GetProperty("category").GetString());
        Assert.Equal("16", sent.GetProperty("query").GetProperty("location").GetString());
        Assert.Equal(768, sent.GetProperty("query").GetProperty("image_vectors")[0].GetArrayLength());
        Assert.Equal(1024, sent.GetProperty("query").GetProperty("text_vector").GetArrayLength());
        Assert.Equal(0, sent.GetProperty("candidates")[0].GetProperty("image_vectors").GetArrayLength());
    }

    [Fact]
    public async Task Disabled_client_is_always_unavailable()
    {
        var client = new DisabledAiClient();

        Assert.False(client.IsConfigured);
        await Assert.ThrowsAsync<AiUnavailableException>(() => client.EmbedTextAsync("wallet", CancellationToken.None));
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private Func<HttpResponseMessage> _next = () => new HttpResponseMessage(HttpStatusCode.OK);

        public Uri? LastUri { get; private set; }

        public string? LastApiKey { get; private set; }

        public string? LastBody { get; private set; }

        public void Respond(HttpStatusCode status, string json) =>
            _next = () => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        public void Throw(Exception exception) => _next = () => throw exception;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            LastApiKey = request.Headers.TryGetValues(HttpAiClient.ApiKeyHeader, out var values) ? values.Single() : null;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return _next();
        }
    }
}
