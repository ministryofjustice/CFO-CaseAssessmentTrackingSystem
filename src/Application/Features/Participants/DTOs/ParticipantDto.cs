using Cfo.Cats.Application.Features.Locations.DTOs;
using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

[Description("Participants")]
public class ParticipantDto
{
    [Description("CATS Identifier")]
    public required string Id { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateTime? RiskDue { get; set; }
    public int? RiskDueInDays { get; set; }
    public string? Nationality { get; set; }

    [Description("Enrolment Status")]
    public EnrolmentStatus? EnrolmentStatus { get; set; }

    [Description("Consent Status")]
    public ConsentStatus? ConsentStatus { get;set; }

    [Description("Date Of First Consent")]
    public DateOnly? DateOfFirstConsent { get; set; }

    [Description("Current Location")]
    public LocationDto CurrentLocation { get; set; } = null!;
    
    [Description("Enrolment Location")]
    public LocationDto? EnrolmentLocation { get; set; }
    
    [Description("Enrolment Justification Reason")]
    public string? EnrolmentLocationJustification { get; set; }

    [Description("Assessment Justification Reason")]
    public string? AssessmentJustification { get; set; }

    public ConsentDto[] Consents { get; set; } = [];

    public RightToWorkDto[] RightToWorks { get; set; } = [];

    public ParticipantNoteDto[] Notes { get; set; } = [];

    public ExternalIdentifierDto[] ExternalIdentifiers {get;set;} = [];

    public string TenantId { get; set; } = null!;

    public string SupportWorker { get;set; } = null!;

    public string? FullName => string.Join(' ', [FirstName, MiddleName, LastName]);

    public DateTime? LastSync { get; set; }
    public DateTime? CalculatedConsentDate { get; set; }

    public DateTime? BioDue { get; set; }
    public int? BioDueInDays { get; set; }

    [Description("Risk Due Reason")]
    public RiskDueReason? RiskDueReason { get; set; }

    public bool IsActive { get; set; }

    public DateOnly? DeactivatedInFeed { get; set; }

    public DateOnly? PostLicenceCaseClosureEnd => DeactivatedInFeed?.AddDays(30);

}