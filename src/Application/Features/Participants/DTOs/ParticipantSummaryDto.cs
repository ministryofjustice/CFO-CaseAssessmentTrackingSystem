using Cfo.Cats.Application.Features.PathwayPlans.DTOs;
using Cfo.Cats.Domain.Entities.Assessments;
using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

/// <summary>
/// Represents the initial dashboard 
/// </summary>
public class ParticipantSummaryDto
{
    public required string Id { get; init; }

    /// <summary>
    /// The full name of the participant
    /// </summary>
    public required string ParticipantName { get; init; }

    /// <summary>
    /// The current location of the participant
    /// </summary>
    public required string Location { get; init; }

    public required LocationType LocationType { get; init; }

    public string? EnrolmentLocation { get; init; }

    /// <summary>
    /// The participant's date of birth
    /// </summary>
    public required DateOnly DateOfBirth { get; init; }
    public DateTime? RiskDue { get; init; }
    public int? RiskDueInDays => (RiskDue - DateTime.UtcNow.Date)?.Days;
    public string? Nationality { get; init; }

    public string? EnrolmentLocationJustification { get; init; }

    /// <summary>
    /// The assessment justification provided by the participant owner
    /// </summary>
    public string? AssessmentJustification { get; init; }

    /// <summary>
    ///  The current enrolment status of the participant
    /// </summary>
    public EnrolmentStatus EnrolmentStatus { get; init; } = EnrolmentStatus.IdentifiedStatus;

    /// <summary>
    ///  The current enrolment status of the participant
    /// </summary>
    public ConsentStatus ConsentStatus { get; init; } = ConsentStatus.PendingStatus;

    public DateOnly? DateOfFirstConsent { get; init; }

    /// <summary>
    /// The person who "owns" this participant's case. Usually the support worker.
    /// </summary>
    public string? OwnerName { get; set; }

    /// <summary>
    /// The id of the user who "owns" this participant's case.
    /// </summary>
    public string? OwnerId { get; init; }

    /// <summary>
    /// The Tenant who "owns" this participant's case. 
    /// </summary>
    public string? TenantName { get; init; }

    /// <summary>
    /// The TenantId of the owner. Used for archive access gating.
    /// </summary>
    public string? OwnerTenantId { get; set; }

    public AssessmentSummaryDto[] Assessments { get; init; } = [];

    public RiskSummaryDto? LatestRisk { get; init; }

    public BioSummaryDto? BioSummary { get; init; }

    public PathwayPlanSummaryDto? PathwayPlan { get; init; }

    public PriSummaryDto? LatestPri { get; init; }

    public bool HasActiveRightToWork { get; init; }
    public bool IsRightToWorkRequired { get; set; }

    public DateTime LastSync { get; init; }

    public DateTime? BioDue { get; init; }
    public int? BioDueInDays => (BioDue - DateTime.UtcNow.Date)?.Days;

    public bool IsActive { get; init; }
    public DateOnly? DeactivatedInFeed { get; init; }
    public DateOnly? PostLicenceCaseClosureEnd => DeactivatedInFeed?.AddDays(30);

    /// <summary>
    ///  The risk due reason of the participant
    /// </summary>
    public RiskDueReason RiskDueReason { get; init; } = RiskDueReason.NewEntry;

}

public class AssessmentSummaryDto
{
    /// <summary>
    /// The id of the latest assessment
    /// </summary>
    public Guid? AssessmentId { get; init; }

    /// <summary>
    /// If there are any assessments, these are the dates the latest one was created.
    /// </summary>
    public DateTime? AssessmentDate { get; init; }

    /// <summary>
    /// Who created the most recent assessment (if available)
    /// </summary>
    public string? AssessmentCreator { get; init; }

    /// <summary>
    /// Has the latest assessment been scored? This can be a surrogate for
    /// submitted and should make the assessment read-only
    /// </summary>
    public bool? AssessmentScored { get; init; }

    /// <summary>
    /// Date the latest assessment has been completed
    /// </summary>
    public DateTime? Completed { get; init; }
}

public class BioSummaryDto
{
    /// <summary>
    /// The id of the one and only Bio, at least for now
    /// </summary>
    public Guid? BioId { get; init; }

    /// <summary>
    /// The date when Bio was created.
    /// </summary>
    public DateTime? BioDate { get; init; }

    /// <summary>
    /// Who created the Bio (if available)
    /// </summary>
    public string? BioCreator { get; init; }

    /// <summary>
    /// Status of the Bio
    /// </summary>
    public BioStatus BioStatus { get; init; } = BioStatus.NotStarted;
}
