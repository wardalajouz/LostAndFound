using LostAndFound.Api.Contracts.Ai;

namespace LostAndFound.Api.Tests.Infrastructure;

public static class AiApi
{
    public static Task<HttpResponseMessage> DescribeAsync(this HttpClient client, string? token, (byte[], string, string) file) =>
        ImageApi.SendFormAsync(client, HttpMethod.Post, "/api/ai/describe", token, ImageApi.Form("image", file));

    public static Task<SmartMatchesResponse> MatchesAsync(this HttpClient client, string token, Guid postId) =>
        client.GetAsync<SmartMatchesResponse>($"/api/users/me/posts/{postId}/matches", token);
}
