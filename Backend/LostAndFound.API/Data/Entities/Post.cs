using LostAndFound.Api.Contracts.Admin;
using LostAndFound.Api.Contracts.Posts;

namespace LostAndFound.Api.Data.Entities;

public sealed class Post
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public User Owner { get; set; } = null!;

    public PostType Type { get; set; }

    public required string ItemName { get; set; }

    public ItemCategory Category { get; set; }

    public required string Color { get; set; }

    public string? Brand { get; set; }

    public required string Description { get; set; }

    public int CampusLocationId { get; set; }

    public CampusLocation CampusLocation { get; set; } = null!;

    public string? AdditionalLocationDetails { get; set; }

    public DateOnly DateOccurred { get; set; }

    /// <summary>Found posts only.</summary>
    public bool HandedToSecurity { get; set; }

    /// <summary>Found posts handed to security only: the office or desk that received the item.</summary>
    public string? SecurityOffice { get; set; }

    /// <summary>Found posts handed to security only. Campus local date.</summary>
    public DateOnly? HandoverDate { get; set; }

    /// <summary>Found posts handed to security only. Campus local time.</summary>
    public TimeOnly? HandoverTime { get; set; }

    /// <summary>Found posts handed to security only. Shown publicly.</summary>
    public string? PickupInstructions { get; set; }

    /// <summary>Found posts only. Never returned publicly.</summary>
    public string? VerificationDetails { get; set; }

    public PostStatus Status { get; set; } = PostStatus.Active;

    /// <summary>Deleting a post sets this to Deleted; rows are never removed.</summary>
    public PostVisibility Visibility { get; set; } = PostVisibility.Visible;

    /// <summary>The AI vector of item name, color and description. Null until indexed.</summary>
    public byte[]? TextEmbedding { get; set; }

    /// <summary>Set when the report is created or changed; the AI indexing then refreshes its vectors and looks for matches.</summary>
    public bool NeedsAiIndexing { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public ICollection<PostImage> Images { get; } = [];
}
