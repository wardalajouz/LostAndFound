using LostAndFound.Api.Contracts.Common;
using LostAndFound.Api.Contracts.Posts;
using LostAndFound.Api.Data.Entities;
using LostAndFound.Api.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services.Posts;

/// <summary>Search, sort, and paging shared by the browse page and "My Items".</summary>
internal static class PostQueryExtensions
{
    /// <summary>Case-insensitive match on item name, description, brand, or color. The text is matched literally.</summary>
    public static IQueryable<Post> MatchingSearch(this IQueryable<Post> posts, string? search) =>
        posts.MatchingSearch(search, alsoMatching: null);

    /// <summary>The same word search, plus the posts in <paramref name="alsoMatching"/> (for example, found by meaning).</summary>
    public static IQueryable<Post> MatchingSearch(this IQueryable<Post> posts, string? search, IReadOnlyCollection<Guid>? alsoMatching)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return posts;
        }

        string pattern = LikeSearch.ContainsPattern(search);
        if (alsoMatching is null || alsoMatching.Count == 0)
        {
            return posts.Where(post =>
                EF.Functions.Like(post.ItemName, pattern, LikeSearch.EscapeCharacter)
                || EF.Functions.Like(post.Description, pattern, LikeSearch.EscapeCharacter)
                || (post.Brand != null && EF.Functions.Like(post.Brand, pattern, LikeSearch.EscapeCharacter))
                || EF.Functions.Like(post.Color, pattern, LikeSearch.EscapeCharacter));
        }

        return posts.Where(post =>
            EF.Functions.Like(post.ItemName, pattern, LikeSearch.EscapeCharacter)
            || EF.Functions.Like(post.Description, pattern, LikeSearch.EscapeCharacter)
            || (post.Brand != null && EF.Functions.Like(post.Brand, pattern, LikeSearch.EscapeCharacter))
            || EF.Functions.Like(post.Color, pattern, LikeSearch.EscapeCharacter)
            || alsoMatching.Contains(post.Id));
    }

    /// <summary>Id is a tie-breaker, so paging is stable when two posts share a timestamp.</summary>
    public static IQueryable<Post> SortedBy(this IQueryable<Post> posts, PostSort sort) => sort == PostSort.Oldest
        ? posts.OrderBy(post => post.CreatedAt).ThenBy(post => post.Id)
        : posts.OrderByDescending(post => post.CreatedAt).ThenByDescending(post => post.Id);

    public static async Task<PagedResponse<TResult>> ToPagedResponseAsync<TResult>(
        this IQueryable<TResult> sortedQuery, int totalCount, PagedQuery paging, CancellationToken cancellationToken)
    {
        List<TResult> items = await sortedQuery
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<TResult>(items, paging.Page, paging.PageSize, totalCount);
    }
}
