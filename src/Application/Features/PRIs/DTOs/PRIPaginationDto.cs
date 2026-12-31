using Cfo.Cats.Application.Features.Locations.DTOs;

namespace Cfo.Cats.Application.Features.PRIs.DTOs;

[Description("PRIs")]
public class PRIPaginationDto
{
    [Description("PRI Id")]
    public required Guid Id { get; set; }

    [Description("Participant Id")]
    public required string ParticipantId { get; set; }

    [Description("Participant Name")]
    public required string ParticipantName { get; set; }

    [Description("First Name")]
    public required string FirstName { get; set; }

    [Description("Last Name")]
    public required string LastName { get; set; }

    [Description("Actual Date Of Release")]
    public DateOnly? ActualReleaseDate { get; set; }

    [Description("Expected Date Of Release")]
    public DateOnly? ExpectedReleaseDate { get; set; }

    [Description("Community Support Worker")]
    public string? AssignedTo { get; private init; }

    [Description("Custody Support Worker")]
    public string? CreatedBy { get; set; }

    public LocationDto? ExpectedReleaseRegion { get; set; }

    [Description("Expected Release Region")]
    public string? ExpectedReleaseRegionName { get; set; }

    public required bool ParticipantIsActive { get; set; }

    public PriStatus Status { get; set; } = PriStatus.Created;

}