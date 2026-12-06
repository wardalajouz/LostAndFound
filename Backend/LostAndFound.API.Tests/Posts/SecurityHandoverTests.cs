using System.Net;
using System.Text.Json;
using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Common;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Localization;
using LostAndFound.Api.Tests.Infrastructure;

namespace LostAndFound.Api.Tests.Posts;

/// <summary>Found items handed to campus security record the office, the handover date and time, and pickup instructions.</summary>
public sealed class SecurityHandoverTests(AdminApiFactory factory) : IClassFixture<AdminApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static Dictionary<string, object?> HandedOver(
        string? securityOffice = "Main Gate Security Office",
        string? handoverDate = "2026-11-02",
        string? handoverTime = "14:30:00",
        string? pickupInstructions = "Bring your student ID, 8 am to 4 pm.") =>
        PostApi.Body(type: "Found", dateOccurred: "2026-11-01", handedToSecurity: true,
            securityOffice: securityOffice, handoverDate: handoverDate, handoverTime: handoverTime, pickupInstructions: pickupInstructions);

    [Fact]
    public async Task Handover_details_are_saved_and_shown_publicly()
    {
        string token = await NewUserAsync();

        PostResponse created = await _client.CreatePostAsync(token, HandedOver(securityOffice: "  Main Gate Security Office  "));
        PostResponse shown = await _client.GetAsync<PostResponse>($"/api/posts/{created.Id}");

        Assert.True(shown.HandedToSecurity);
        Assert.Equal(new SecurityHandoverResponse("Main Gate Security Office", new DateOnly(2026, 11, 2), new TimeOnly(14, 30), "Bring your student ID, 8 am to 4 pm."), shown.Handover);
        Assert.Equal(created.Handover, shown.Handover);
    }

    [Fact]
    public async Task Time_is_returned_as_hours_minutes_and_seconds()
    {
        string token = await NewUserAsync();
        PostResponse created = await _client.CreatePostAsync(token, HandedOver());

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Get, $"/api/posts/{created.Id}", token: null);
        JsonElement handover = (await response.ReadJsonAsync()).GetProperty("handover");

        Assert.Equal("14:30:00", handover.GetProperty("time").GetString());
        Assert.Equal("2026-11-02", handover.GetProperty("date").GetString());
    }

    [Fact]
    public async Task Time_from_a_browser_time_input_without_seconds_is_accepted()
    {
        string token = await NewUserAsync();

        PostResponse created = await _client.CreatePostAsync(token, HandedOver(handoverTime: "09:05"));

        Assert.Equal(new TimeOnly(9, 5), created.Handover!.Time);
    }

    [Fact]
    public async Task Pickup_instructions_are_optional()
    {
        string token = await NewUserAsync();

        PostResponse created = await _client.CreatePostAsync(token, HandedOver(pickupInstructions: "   "));

        Assert.Null(created.Handover!.PickupInstructions);
    }

    [Theory]
    [InlineData(null, "2026-11-02", "14:30:00", "SecurityOffice")]
    [InlineData("   ", "2026-11-02", "14:30:00", "SecurityOffice")]
    [InlineData("Main Gate", null, "14:30:00", "HandoverDate")]
    [InlineData("Main Gate", "2026-11-02", null, "HandoverTime")]
    [InlineData("Main Gate", "2026-10-31", "14:30:00", "HandoverDate")]
    public async Task Missing_or_impossible_handover_details_return_400(string? office, string? date, string? time, string field)
    {
        string token = await NewUserAsync();
        var body = HandedOver(securityOffice: office, handoverDate: date, handoverTime: time);
        body["securityOffice"] = office;
        body["handoverDate"] = date;
        body["handoverTime"] = time;

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Post, "/api/posts", token, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty(field, out _), field);
    }

    [Fact]
    public async Task Handover_in_the_future_returns_400()
    {
        string token = await NewUserAsync();
        DateTime later = CampusTime.ToLocal(DateTimeOffset.UtcNow).DateTime.AddHours(2);
        string today = DateOnly.FromDateTime(CampusTime.ToLocal(DateTimeOffset.UtcNow).DateTime).ToString("yyyy-MM-dd");
        var body = HandedOver(handoverDate: DateOnly.FromDateTime(later).ToString("yyyy-MM-dd"), handoverTime: TimeOnly.FromDateTime(later).ToString("HH:mm:ss"));
        body["dateOccurred"] = today;

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Post, "/api/posts", token, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty("HandoverTime", out _));
    }

    [Fact]
    public async Task Handover_a_minute_ahead_is_accepted_for_slightly_fast_device_clocks()
    {
        string token = await NewUserAsync();
        DateTime soon = CampusTime.ToLocal(DateTimeOffset.UtcNow).DateTime.AddMinutes(1);
        var body = HandedOver(handoverDate: DateOnly.FromDateTime(soon).ToString("yyyy-MM-dd"), handoverTime: TimeOnly.FromDateTime(soon).ToString("HH:mm:ss"));
        body["dateOccurred"] = DateOnly.FromDateTime(soon).ToString("yyyy-MM-dd");

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Post, "/api/posts", token, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("securityOffice", "Main Gate")]
    [InlineData("handoverDate", "2026-11-02")]
    [InlineData("handoverTime", "14:30:00")]
    [InlineData("pickupInstructions", "Ask at the desk")]
    public async Task Handover_details_without_handed_to_security_return_400(string field, string value)
    {
        string token = await NewUserAsync();
        var body = PostApi.Body(type: "Found");
        body[field] = value;

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Post, "/api/posts", token, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Blank_handover_text_without_handed_to_security_is_ignored()
    {
        string token = await NewUserAsync();
        var body = PostApi.Body(type: "Found");
        body["securityOffice"] = "";
        body["pickupInstructions"] = "  ";

        PostResponse created = await _client.CreatePostAsync(token, body);

        Assert.False(created.HandedToSecurity);
        Assert.Null(created.Handover);
    }

    [Fact]
    public async Task Lost_posts_cannot_be_handed_to_security()
    {
        string token = await NewUserAsync();
        var body = HandedOver();
        body["type"] = "Lost";

        HttpResponseMessage response = await _client.SendAsync(HttpMethod.Post, "/api/posts", token, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Editing_can_change_the_handover_and_unticking_removes_it()
    {
        string token = await NewUserAsync();
        PostResponse created = await _client.CreatePostAsync(token, PostApi.Body(type: "Found", dateOccurred: "2026-11-01"));

        var update = PostApi.UpdateBody(HandedOver(securityOffice: "Library Security Desk", handoverTime: "08:00:00"));
        HttpResponseMessage handed = await _client.SendAsync(HttpMethod.Put, $"/api/posts/{created.Id}", token, update);
        PostResponse afterHanding = await _client.GetAsync<PostResponse>($"/api/posts/{created.Id}");

        HttpResponseMessage unticked = await _client.SendAsync(HttpMethod.Put, $"/api/posts/{created.Id}", token,
            PostApi.UpdateBody(PostApi.Body(type: "Found", dateOccurred: "2026-11-01")));
        PostResponse afterUnticking = await _client.GetAsync<PostResponse>($"/api/posts/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, handed.StatusCode);
        Assert.Equal("Library Security Desk", afterHanding.Handover!.Office);
        Assert.Equal(new TimeOnly(8, 0), afterHanding.Handover.Time);
        Assert.Equal(HttpStatusCode.OK, unticked.StatusCode);
        Assert.False(afterUnticking.HandedToSecurity);
        Assert.Null(afterUnticking.Handover);
        await factory.WithDbAsync(async db =>
        {
            var post = await db.Posts.FindAsync(created.Id);
            Assert.Null(post!.SecurityOffice);
            Assert.Null(post.HandoverDate);
            Assert.Null(post.HandoverTime);
            Assert.Null(post.PickupInstructions);
        });
    }

    [Fact]
    public async Task Security_handover_page_lists_the_handover_details()
    {
        string marker = PostApi.Marker();
        string token = await NewUserAsync();
        var body = HandedOver(securityOffice: "Gate 3 Desk");
        body["itemName"] = marker;
        await _client.CreatePostAsync(token, body);
        string admin = await _client.AdminTokenAsync();

        PagedResponse<AdminPostResponse> page = await _client.AdminPostsAsync(admin, $"handedToSecurity=true&search={marker}");

        AdminPostResponse item = Assert.Single(page.Items);
        Assert.Equal("Gate 3 Desk", item.Handover!.Office);
        Assert.Equal(new DateOnly(2026, 11, 2), item.Handover.Date);
    }

    [Fact]
    public async Task Older_posts_handed_to_security_without_details_show_no_handover()
    {
        string token = await NewUserAsync();
        PostResponse created = await _client.CreatePostAsync(token, HandedOver());
        await factory.WithDbAsync(async db =>
        {
            var post = await db.Posts.FindAsync(created.Id);
            post!.SecurityOffice = null;
            post.HandoverDate = null;
            post.HandoverTime = null;
            await db.SaveChangesAsync();
        });

        PostResponse shown = await _client.GetAsync<PostResponse>($"/api/posts/{created.Id}");

        Assert.True(shown.HandedToSecurity);
        Assert.Null(shown.Handover);
    }

    private Task<string> NewUserAsync() => _client.RegisterAndGetTokenAsync(ApiClientExtensions.UniqueEmail());
}
