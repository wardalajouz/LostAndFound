using LostAndFound.Api.Contracts.Posts;

namespace LostAndFound.Api.Contracts.Ai;

/// <summary>
/// What the AI suggests for the report form. Only a suggestion: the user checks and edits every field,
/// and the category they choose is the one that is saved and used for matching.
/// </summary>
public sealed record DescriptionSuggestionResponse(ItemCategory? Category, string? Color, string? Brand, string Description);
