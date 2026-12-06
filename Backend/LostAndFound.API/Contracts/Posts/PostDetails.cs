using System.ComponentModel.DataAnnotations;
using LostAndFound.Api.Localization;

namespace LostAndFound.Api.Contracts.Posts;

/// <summary>Fields shared by create and update post requests.</summary>
public abstract record PostDetails : IValidatableObject
{
    /// <summary>How far ahead of the server clock a handover time may be, for devices whose clocks run slightly fast.</summary>
    public static readonly TimeSpan HandoverClockTolerance = TimeSpan.FromMinutes(5);

    [Required, StringLength(100, MinimumLength = 2)]
    public required string ItemName { get; init; }

    public required ItemCategory Category { get; init; }

    [Required, StringLength(50)]
    public required string Color { get; init; }

    [StringLength(50)]
    public string? Brand { get; init; }

    [Required, StringLength(2000, MinimumLength = 10)]
    public required string Description { get; init; }

    [Range(1, int.MaxValue)]
    public required int CampusLocationId { get; init; }

    [StringLength(300)]
    public string? AdditionalLocationDetails { get; init; }

    public required DateOnly DateOccurred { get; init; }

    /// <summary>Found posts only. When true, the security office, handover date and handover time are required.</summary>
    public bool HandedToSecurity { get; init; }

    [StringLength(100)]
    public string? SecurityOffice { get; init; }

    /// <summary>Campus local date the item was handed over.</summary>
    public DateOnly? HandoverDate { get; init; }

    /// <summary>Campus local time the item was handed over.</summary>
    public TimeOnly? HandoverTime { get; init; }

    /// <summary>Shown publicly, for example opening hours of the security office.</summary>
    [StringLength(500)]
    public string? PickupInstructions { get; init; }

    /// <summary>Found posts only. Never returned publicly.</summary>
    [StringLength(1000)]
    public string? VerificationDetails { get; init; }

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        if (DateOccurred > CampusTime.Today(now))
        {
            yield return new ValidationResult("Date cannot be in the future.", [nameof(DateOccurred)]);
        }

        IEnumerable<ValidationResult> handoverResults = HandedToSecurity
            ? ValidateHandover(CampusTime.ToLocal(now).DateTime)
            : RejectHandoverWithoutSecurity();

        foreach (ValidationResult result in handoverResults)
        {
            yield return result;
        }
    }

    private IEnumerable<ValidationResult> ValidateHandover(DateTime campusNow)
    {
        if (string.IsNullOrWhiteSpace(SecurityOffice))
        {
            yield return new ValidationResult("Enter the security office that received the item.", [nameof(SecurityOffice)]);
        }

        if (HandoverDate is not { } date)
        {
            yield return new ValidationResult("Enter the handover date.", [nameof(HandoverDate)]);
        }
        else if (date < DateOccurred)
        {
            yield return new ValidationResult("The handover date cannot be before the date the item was found.", [nameof(HandoverDate)]);
        }

        if (HandoverTime is not { } time)
        {
            yield return new ValidationResult("Enter the handover time.", [nameof(HandoverTime)]);
        }
        else if (HandoverDate is { } handoverDate && handoverDate.ToDateTime(time) > campusNow + HandoverClockTolerance)
        {
            yield return new ValidationResult("The handover date and time cannot be in the future.", [nameof(HandoverDate), nameof(HandoverTime)]);
        }
    }

    private IEnumerable<ValidationResult> RejectHandoverWithoutSecurity()
    {
        if (!string.IsNullOrWhiteSpace(SecurityOffice) || HandoverDate is not null || HandoverTime is not null
            || !string.IsNullOrWhiteSpace(PickupInstructions))
        {
            yield return new ValidationResult(
                "Handover details are only for items handed to security.",
                [nameof(SecurityOffice), nameof(HandoverDate), nameof(HandoverTime), nameof(PickupInstructions)]);
        }
    }
}
