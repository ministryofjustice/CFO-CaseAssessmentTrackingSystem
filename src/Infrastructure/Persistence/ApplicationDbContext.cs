using System.Reflection;
using Cfo.Cats.Application.Outbox;
using Cfo.Cats.Domain.Entities.Activities;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Entities.Assessments;
using Cfo.Cats.Domain.Entities.Documents;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.Entities.Bios;
using Cfo.Cats.Domain.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Cfo.Cats.Domain.Entities.Inductions;
using Cfo.Cats.Domain.Entities.Notifications;
using Cfo.Cats.Domain.Entities.ManagementInformation;
using Cfo.Cats.Domain.Entities.PRIs;
using Cfo.Cats.Domain.Labels;
using Cfo.Cats.Domain.ParticipantLabels;
using Cfo.Cats.Domain.HelpLinks;
using Cfo.Cats.Domain.Announcements;

namespace Cfo.Cats.Infrastructure.Persistence;

#nullable disable
public class ApplicationDbContext
    : IdentityDbContext<
        ApplicationUser,
        ApplicationRole,
        string,
        ApplicationUserClaim,
        ApplicationUserRole,
        UserLogin,
        ApplicationRoleClaim,
        ApplicationUserToken
    >,
        IApplicationDbContext,
        IDataProtectionKeyContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();

    public DbSet<Contract> Contracts => Set<Contract>();

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<GeneratedDocument> GeneratedDocuments => Set<GeneratedDocument>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<PathwayPlan> PathwayPlans => Set<PathwayPlan>();
    public DbSet<Risk> Risks => Set<Risk>();
    public DbSet<ParticipantAssessment> ParticipantAssessments => Set<ParticipantAssessment>();

    public DbSet<ParticipantBio> ParticipantBios => Set<ParticipantBio>();
    public DbSet<KeyValue> KeyValues => Set<KeyValue>();
    
    
    public DbSet<ParticipantEnrolmentHistory> ParticipantEnrolmentHistories => Set<ParticipantEnrolmentHistory>();
    public DbSet<ParticipantLocationHistory> ParticipantLocationHistories => Set<ParticipantLocationHistory>();
    public DbSet<ParticipantOwnershipHistory> ParticipantOwnershipHistories => Set<ParticipantOwnershipHistory>();
    public DbSet<ParticipantActiveStatusHistory> ParticipantActiveStatusHistories => Set<ParticipantActiveStatusHistory>();

    public DbSet<ParticipantContactDetail> ParticipantContactDetails => Set<ParticipantContactDetail>();

    public DbSet<Location> Locations => Set<Location>();

    public DbSet<Timeline> Timelines => Set<Timeline>();
    public DbSet<EnrolmentPqaQueueEntry> EnrolmentPqaQueue => Set<EnrolmentPqaQueueEntry>();
    public DbSet<EnrolmentQa1QueueEntry> EnrolmentQa1Queue => Set<EnrolmentQa1QueueEntry>();
    public DbSet<EnrolmentQa2QueueEntry> EnrolmentQa2Queue => Set<EnrolmentQa2QueueEntry>();
    public DbSet<EnrolmentEscalationQueueEntry> EnrolmentEscalationQueue => Set<EnrolmentEscalationQueueEntry>();

    public DbSet<PasswordHistory> PasswordHistories => Set<PasswordHistory>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<LocationMapping> LocationMappings => Set<LocationMapping>();

    public DbSet<IdentityAuditTrail> IdentityAuditTrails => Set<IdentityAuditTrail>();

    public DbSet<HubInduction> HubInductions => Set<HubInduction>();

    public DbSet<WingInduction> WingInductions => Set<WingInduction>();

    public DbSet<ParticipantAccessAuditTrail> AccessAuditTrails => Set<ParticipantAccessAuditTrail>();
    public DbSet<DocumentAuditTrail> DocumentAuditTrails => Set<DocumentAuditTrail>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<EducationTrainingActivity> EducationTrainingActivities => Set<EducationTrainingActivity>();
    public DbSet<EmploymentActivity> EmploymentActivities => Set<EmploymentActivity>();
    public DbSet<ISWActivity> ISWActivities => Set<ISWActivity>();
    public DbSet<NonISWActivity> NonISWActivities => Set<NonISWActivity>();

    public DbSet<ParticipantIncomingTransferQueueEntry> ParticipantIncomingTransferQueue => Set<ParticipantIncomingTransferQueueEntry>();
    public DbSet<ParticipantOutgoingTransferQueueEntry> ParticipantOutgoingTransferQueue => Set<ParticipantOutgoingTransferQueueEntry>();

    public DbSet<ActivityPqaQueueEntry> ActivityPqaQueue => Set<ActivityPqaQueueEntry>();
    public DbSet<ActivityQa1QueueEntry> ActivityQa1Queue => Set<ActivityQa1QueueEntry>();
    public DbSet<ActivityQa2QueueEntry> ActivityQa2Queue => Set<ActivityQa2QueueEntry>();
    public DbSet<ActivityEscalationQueueEntry> ActivityEscalationQueue => Set<ActivityEscalationQueueEntry>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Cfo.Cats.Application.Features.HmppsExternalApi.Caching.HmppsCachedResponse> HmppsCachedResponses => Set<Cfo.Cats.Application.Features.HmppsExternalApi.Caching.HmppsCachedResponse>();

    public DbSet<EnrolmentPayment> EnrolmentPayments => Set<EnrolmentPayment>();
    public DbSet<InductionPayment> InductionPayments => Set<InductionPayment>();
    public DbSet<ActivityPayment> ActivityPayments => Set<ActivityPayment>();
    public DbSet<EducationPayment> EducationPayments => Set<EducationPayment>();

    public DbSet<EmploymentPayment> EmploymentPayments => Set<EmploymentPayment>();

    public DbSet<PRI> PRIs => Set<PRI>();
    public DbSet<PriCode> PriCodes => Set<PriCode>();

    public DbSet<DateDimension> DateDimensions => Set<DateDimension>();

    public DbSet<ContractTarget> ContractTargets => Set<ContractTarget>();

    public DbSet<ParticipantEngagement> ParticipantEngagements => Set<ParticipantEngagement>();

    public DbSet<UsageEvent> UsageEvents => Set<UsageEvent>();

    public DbSet<SupportAndReferralPayment> SupportAndReferralPayments => Set<SupportAndReferralPayment>();
    public DbSet<ReassessmentPayment> ReassessmentPayments => Set<ReassessmentPayment>();

    public DbSet<OutcomeQualityDipSample> OutcomeQualityDipSamples => Set<OutcomeQualityDipSample>();
    public DbSet<OutcomeQualityDipSampleParticipant> OutcomeQualityDipSampleParticipants => Set<OutcomeQualityDipSampleParticipant>();
    public DbSet<Objective> Objectives => Set<Objective>();
    
    public DbSet<ObjectiveTask> ObjectiveTasks => Set<ObjectiveTask>();
    public DbSet<Label> Labels => Set<Label>();

    public DbSet<HelpLink> HelpLinks => Set<HelpLink>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AnnouncementType> AnnouncementTypes => Set<AnnouncementType>();

    public DbSet<PathwayPlanReview> PathwayPlanReviews => Set<PathwayPlanReview>();
    
    public DbSet<ArchivedCase> ArchivedCases => Set<ArchivedCase>();
    
    public DbSet<ParticipantLabel> ParticipantLabels => Set<ParticipantLabel>();

    public DbSet<ProviderFeedbackEnrolment> ProviderFeedbackEnrolments => Set<ProviderFeedbackEnrolment>();
    public DbSet<ProviderFeedbackActivity> ProviderFeedbackActivities => Set<ProviderFeedbackActivity>(); 
    
    public DbSet<ActivityFeedback> ActivityFeedbacks => Set<ActivityFeedback>(); 
    
    public DbSet<EnrolmentFeedback> EnrolmentFeedbacks => Set<EnrolmentFeedback>(); 
    
    public DbSet<Initiative> Initiatives => Set<Initiative>();
    public DbSet<InitiativeObjective> InitiativeObjectives => Set<InitiativeObjective>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured) { }
    }
}

