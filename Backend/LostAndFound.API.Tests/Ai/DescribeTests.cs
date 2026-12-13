using System.Net;
using System.Net.Http.Json;
using System.Text;
using LostAndFound.Api.Ai;
using LostAndFound.Api.Contracts.Ai;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Tests.Infrastructure;

namespace LostAndFound.Api.Tests.Ai;

/// <summary>"Generate Description" on the report form.</summary>
public sealed class DescribeTests : IAsyncLifetime
{
    private readonly AiApiFactory _factory = new();
    private HttpClient _client = null!;
    private string _token = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        _token = await _client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<DescriptionSuggestionResponse> DescribeOkAsync((byte[], string, string) file)
    {
        HttpResponseMessage response = await _client.DescribeAsync(_token, file);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DescriptionSuggestionResponse>(ApiClientExtensions.Json))!;
    }

    [Fact]
    public async Task Guests_cannot_use_it()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.DescribeAsync(null, ImageApi.Jpeg())).StatusCode);
        Assert.Empty(_factory.Ai.ImagesDescribed);
    }

    [Fact]
    public async Task Returns_the_suggestion()
    {
        DescriptionSuggestionResponse suggestion = await DescribeOkAsync(ImageApi.Jpeg());

        Assert.Equal(new DescriptionSuggestionResponse(ItemCategory.Accessories, "brown", null, "A brown leather wallet."), suggestion);
    }

    [Theory]
    [InlineData("Jewellery")]
    [InlineData("accessories")]
    [InlineData("7")]
    [InlineData(null)]
    public async Task A_category_outside_the_list_is_left_for_the_user(string? category)
    {
        _factory.Ai.Description = new AiDescription(category, "gold", "  ", "  A gold ring.  ");

        DescriptionSuggestionResponse suggestion = await DescribeOkAsync(ImageApi.Jpeg());

        Assert.Null(suggestion.Category);
        Assert.Null(suggestion.Brand);
        Assert.Equal("A gold ring.", suggestion.Description);
    }

    [Fact]
    public async Task Long_values_are_cut_to_the_form_limits()
    {
        _factory.Ai.Description = new AiDescription("Keys", new string('c', 80), new string('b', 80), new string('d', 2500));

        DescriptionSuggestionResponse suggestion = await DescribeOkAsync(ImageApi.Jpeg());

        Assert.Equal((50, 50, 2000), (suggestion.Color!.Length, suggestion.Brand!.Length, suggestion.Description.Length));
    }

    [Fact]
    public async Task The_ai_receives_a_cleaned_webp_without_metadata()
    {
        byte[] withGps = TestImages.WithExif(TestImages.Jpeg(), orientation: 1, description: "SECRET-camera-note");

        await DescribeOkAsync((withGps, "photo.jpg", "image/jpeg"));

        byte[] sent = Assert.Single(_factory.Ai.ImagesDescribed);
        Assert.True(TestImages.IsWebp(sent));
        Assert.DoesNotContain("SECRET-camera-note", Encoding.Latin1.GetString(sent));
    }

    [Fact]
    public async Task Nothing_is_stored()
    {
        await DescribeOkAsync(ImageApi.Jpeg());

        Assert.Empty(_factory.StoredFiles());
    }

    [Theory]
    [InlineData("gif")]
    [InlineData("text")]
    public async Task Invalid_files_are_400_and_never_reach_the_ai(string kind)
    {
        (byte[], string, string) file = kind == "gif"
            ? (TestImages.Gif1x1(), "a.gif", "image/gif")
            : ("hello"u8.ToArray(), "a.jpg", "image/jpeg");

        HttpResponseMessage response = await _client.DescribeAsync(_token, file);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty("Image", out _));
        Assert.Empty(_factory.Ai.ImagesDescribed);
    }

    [Fact]
    public async Task No_suggestion_from_the_model_is_503()
    {
        _factory.Ai.Description = null;

        HttpResponseMessage response = await _client.DescribeAsync(_token, ImageApi.Jpeg());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("write the description yourself", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Ai_service_down_is_503()
    {
        _factory.Ai.Available = false;

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _client.DescribeAsync(_token, ImageApi.Jpeg())).StatusCode);
    }

    [Fact]
    public async Task Image_the_ai_cannot_read_is_400()
    {
        _factory.Ai.RejectImages = true;

        HttpResponseMessage response = await _client.DescribeAsync(_token, ImageApi.Jpeg());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty("Image", out _));
    }

    [Fact]
    public async Task Requests_beyond_the_limit_get_429()
    {
        await using var factory = new LowLimitFactory();
        HttpClient client = factory.CreateClient();
        string token = await client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());

        HttpResponseMessage first = await client.DescribeAsync(token, ImageApi.Jpeg());
        HttpResponseMessage second = await client.DescribeAsync(token, ImageApi.Jpeg());

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.True(second.Headers.Contains("Retry-After"));
    }

    private sealed class LowLimitFactory : AiApiFactory
    {
        protected override IReadOnlyDictionary<string, string> AiSettings =>
            new Dictionary<string, string>(base.AiSettings) { ["RateLimiting:Ai:PermitLimit"] = "1" };
    }
}
