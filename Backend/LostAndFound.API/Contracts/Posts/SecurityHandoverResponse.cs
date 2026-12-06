namespace LostAndFound.Api.Contracts.Posts;

/// <summary>Where and when a found item was handed to campus security. Date and time are campus local time.</summary>
public sealed record SecurityHandoverResponse(string Office, DateOnly Date, TimeOnly Time, string? PickupInstructions);
