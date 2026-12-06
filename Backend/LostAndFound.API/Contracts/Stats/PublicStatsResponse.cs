namespace LostAndFound.Api.Contracts.Stats;

/// <summary>Numbers for the "Findly in Numbers" section of the home page. Only publicly visible posts are counted.</summary>
public sealed record PublicStatsResponse(int TotalReports, int ReturnedItems);
