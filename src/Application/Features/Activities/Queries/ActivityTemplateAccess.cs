using Cfo.Cats.Domain.Entities.Activities;

namespace Cfo.Cats.Application.Features.Activities.Queries;

public static class ActivityTemplateAccess
{
    public class Template
    {
        public Guid ActivityId { get; init; }
        public Guid? DocumentId { get; init; }
    }

    public static IQueryable<Template> VisibleTemplates(IApplicationDbContext db, string? tenantId)
    {
        var archivedStatus = EnrolmentStatus.ArchivedStatus;
        var activities = db.Activities.AsNoTracking()
            .Where(a => !string.IsNullOrEmpty(tenantId) && a.TenantId.StartsWith(tenantId))
            .Where(a => a.Participant != null && a.Participant.EnrolmentStatus != archivedStatus);

        return activities.Select(a => new Template
        {
            ActivityId = a.Id,
            DocumentId = db.EducationTrainingActivities
                .Where(e => e.Id == a.Id && e.DocumentId != Guid.Empty)
                .Select(e => (Guid?)e.DocumentId)
                .Concat(db.EmploymentActivities
                    .Where(e => e.Id == a.Id && e.DocumentId != Guid.Empty)
                    .Select(e => (Guid?)e.DocumentId))
                .Concat(db.ISWActivities
                    .Where(e => e.Id == a.Id && e.DocumentId != Guid.Empty)
                    .Select(e => (Guid?)e.DocumentId))
                .FirstOrDefault()
        });
    }

    public static IQueryable<Activity> VisibleTemplate(
        IApplicationDbContext db, Guid activityId, Guid documentId, string tenantId)
    {
        var archivedStatus = EnrolmentStatus.ArchivedStatus;
        return db.Activities.AsNoTracking()
            .Where(a => a.Id == activityId && a.TenantId.StartsWith(tenantId))
            .Where(a => a.Participant != null && a.Participant.EnrolmentStatus != archivedStatus)
            .Where(a => db.EducationTrainingActivities.Any(e => e.Id == a.Id && e.DocumentId == documentId)
                || db.EmploymentActivities.Any(e => e.Id == a.Id && e.DocumentId == documentId)
                || db.ISWActivities.Any(e => e.Id == a.Id && e.DocumentId == documentId));
    }
}
