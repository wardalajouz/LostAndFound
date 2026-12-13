using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.Contracts.Ai;

public sealed record DescribeImageRequest
{
    /// <summary>The item photo. File type and size are checked like any other upload.</summary>
    [Required]
    public required IFormFile Image { get; init; }
}
