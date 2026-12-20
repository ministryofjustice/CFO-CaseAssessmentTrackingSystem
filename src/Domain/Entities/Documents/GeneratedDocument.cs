using Ardalis.SmartEnum;
using Cfo.Cats.Domain.Events;

namespace Cfo.Cats.Domain.Entities.Documents;

public class GeneratedDocument : Document
{
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    private GeneratedDocument() : base(string.Empty, string.Empty, DocumentType.Document) { }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.

    private GeneratedDocument(DocumentTemplate template, string title, string description, string createdBy, string tenantId, string? searchCriteria = null) : base(title, description, DocumentType.Excel)
    {
        Template = template;
        CreatedBy = createdBy;
        TenantId = tenantId;
        SearchCriteriaUsed = searchCriteria;
        Status = DocumentStatus.Processing;
        ExpiresOn = DateTime.Today.AddDays(8);
        AddDomainEvent(new GeneratedDocumentCreatedDomainEvent(this));
    }

    public static GeneratedDocument Create(DocumentTemplate template, string title, string description, string createdBy, string tenantId, string? searchCriteria = null) 
        => new(template, title, description, createdBy, tenantId, searchCriteria);

    public GeneratedDocument WithStatus(DocumentStatus status)
    {
        Status = status;
        return this;
    }

    public GeneratedDocument WithExpiry(DateTime expiresOn)
    {
        ExpiresOn = expiresOn;
        return this;
    }

    public string? SearchCriteriaUsed { get; private set; }

    public DocumentStatus Status { get; private set; }

    public DateTime ExpiresOn { get; private set; }

    public DocumentTemplate Template { get; private set; }
}

public enum DocumentStatus
{
    Available,
    Processing,
    Error
}

public class DocumentTemplate : SmartEnum<DocumentTemplate>
{
    private DocumentTemplate(string name, int value) : base(name, value) { }

    public static readonly DocumentTemplate CaseWorkload = new(nameof(CaseWorkload), 0);
    public static readonly DocumentTemplate KeyValues = new(nameof(KeyValues), 1);
    public static readonly DocumentTemplate RiskDue = new(nameof(RiskDue), 2);
    public static readonly DocumentTemplate RiskDueAggregate = new(nameof(RiskDueAggregate), 3);
    public static readonly DocumentTemplate Participants = new(nameof(Participants), 4);
    public static readonly DocumentTemplate PqaActivities = new(nameof(PqaActivities), 5);
    public static readonly DocumentTemplate PqaEnrolments = new(nameof(PqaEnrolments), 6);
    public static readonly DocumentTemplate ActivityPayments = new(nameof(ActivityPayments), 7);
    public static readonly DocumentTemplate EducationPayments = new(nameof(EducationPayments), 8);
    public static readonly DocumentTemplate EmploymentPayments = new(nameof(EmploymentPayments), 9);
    public static readonly DocumentTemplate EnrolmentPayments = new(nameof(EnrolmentPayments), 10);
    public static readonly DocumentTemplate InductionPayments = new(nameof(InductionPayments), 11);
    public static readonly DocumentTemplate SupportAndReferralPayments = new(nameof(SupportAndReferralPayments), 12);
    public static readonly DocumentTemplate ParticipantsLatestEngagement = new(nameof(ParticipantsLatestEngagement), 13);
    public static readonly DocumentTemplate EnrolmentAdvisoriesToProvider = new(nameof(EnrolmentAdvisoriesToProvider), 14);
    public static readonly DocumentTemplate ActivitiesAdvisoriesToProvider = new(nameof(ActivitiesAdvisoriesToProvider), 15);
    public static readonly DocumentTemplate ProviderFeedback = new(nameof(ProviderFeedback), 16);
    public static readonly DocumentTemplate ArchivedCasesBehaviour = new(nameof(ArchivedCasesBehaviour), 17);
    public static readonly DocumentTemplate CumulativeFigures = new(nameof(CumulativeFigures), 100);
    public static readonly DocumentTemplate OutcomeQualityDipSample = new(nameof(OutcomeQualityDipSample), 500);
    public static readonly DocumentTemplate Initiatives = new(nameof(Initiatives), 900);
    public static readonly DocumentTemplate InitiativeObjectivesDashboard = new(nameof(InitiativeObjectivesDashboard), 1300);
    public static readonly DocumentTemplate Users = new(nameof(Users), 1400);
    public static readonly DocumentTemplate IdentityAuditTrails = new(nameof(IdentityAuditTrails), 1401);
    public static readonly DocumentTemplate Activities = new(nameof(Activities), 18);
    public static readonly DocumentTemplate ActivePRIs = new(nameof(ActivePRIs), 19);
    public static readonly DocumentTemplate EngagementsByLocation = new(nameof(EngagementsByLocation), 20);
    public static readonly DocumentTemplate EnrolmentPaymentsSummary = new(nameof(EnrolmentPaymentsSummary), 21);
    public static readonly DocumentTemplate InductionPaymentsSummary = new(nameof(InductionPaymentsSummary), 22);
    public static readonly DocumentTemplate SupportAndReferralPaymentsSummary = new(nameof(SupportAndReferralPaymentsSummary), 23);
    public static readonly DocumentTemplate ActivityPaymentsSummary = new(nameof(ActivityPaymentsSummary), 24);
    public static readonly DocumentTemplate EducationPaymentsSummary = new(nameof(EducationPaymentsSummary), 25);
    public static readonly DocumentTemplate EmploymentPaymentsSummary = new(nameof(EmploymentPaymentsSummary), 26);
    public static readonly DocumentTemplate ParticipantNeeds = new(nameof(ParticipantNeeds), 27);
    public static readonly DocumentTemplate ParticipantNeedsSummary = new(nameof(ParticipantNeedsSummary), 28);
    public static readonly DocumentTemplate PerformanceEnrolments = new(nameof(PerformanceEnrolments), 1800);
    public static readonly DocumentTemplate PerformanceInductions= new(nameof(PerformanceInductions), 1900);
    public static readonly DocumentTemplate PerformanceSupportAndReferral = new(nameof(PerformanceSupportAndReferral), 2000);
    public static readonly DocumentTemplate PerformanceActivities = new(nameof(PerformanceActivities), 2100);
    public static readonly DocumentTemplate PerformanceEducationAndTraining = new(nameof(PerformanceEducationAndTraining), 2200);
    public static readonly DocumentTemplate PerformanceEmployments= new(nameof(PerformanceEmployments), 2300);
    public static readonly DocumentTemplate PerformanceReassessments = new(nameof(PerformanceReassessments), 2400);
    public static readonly DocumentTemplate PerformanceRecentApprovedActivities = new(nameof(PerformanceRecentApprovedActivities), 2500);
    public static readonly DocumentTemplate TasksDue = new(nameof(TasksDue), 2600);
    public static readonly DocumentTemplate QaOfficerStats = new(nameof(QaOfficerStats), 2700);
}
