using LostAndFound.Api.Contracts.Posts;

namespace LostAndFound.Api.Contracts.Ai;

/// <summary>Pending: the report is still being analysed. Unavailable: the AI service is off or cannot be reached.</summary>
public enum SmartMatchStatus { Ready, Pending, Unavailable }

/// <summary>Score is between 0 and 1. It is an estimate, not proof that two reports are the same item.</summary>
public sealed record SmartMatchResponse(PostSummaryResponse Post, double Score);

public sealed record SmartMatchesResponse(SmartMatchStatus Status, IReadOnlyList<SmartMatchResponse> Matches);
