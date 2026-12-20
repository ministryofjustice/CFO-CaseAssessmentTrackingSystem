using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

[Description("Participant Needs")]
public class ParticipantNeedsDto
{
    [Description("Participant Id")]
    public string Id { get; set; } = default!;

    public string FirstName { get; set; } = default!;

    public string LastName { get; set; } = default!;

    [Description("Participant")]
    public string ParticipantName => $"{FirstName} {LastName}";

    [Description("Status")]
    public EnrolmentStatus EnrolmentStatus { get; set; } = default!;

    [Description("Location")]
    public string CurrentLocation { get; set; } = default!;

    [Description("Enrolled At")]
    public string? EnrolmentLocation { get; set; }

    [Description("Assignee")]
    public string Owner { get; set; } = default!;

    [Description("Tenant")]
    public string Tenant { get; set; } = default!;

    [Description("Risk Due")]
    public DateTime? RiskDue { get; set; }

    public Guid AssessmentId { get; set; }

    [Description("Assessment Completed")]
    public DateTime AssessmentCompleted { get; set; }

    /// <summary>
    /// The pathway scores from the participant's latest completed assessment.
    /// </summary>
    public PathwayScore[] Scores { get; set; } = [];
}
