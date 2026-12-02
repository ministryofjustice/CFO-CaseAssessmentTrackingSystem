using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Entities.Activities;

namespace Cfo.Cats.Application.Features.Activities.Queries;

public static class GetActivityDecisionHistory
{
    public record Note(string Message, string? UserId, DateTime? Created, string Kind, string? ReturnReason);

    public record Entry(string Stage, string Outcome, string? UserId, DateTime? LastUpdated, Note[] Notes);

    [RequestAuthorize(Policy = SecurityPolicies.ServiceDeskManagement)]
    public class Query : IQuery<Result<Entry[]>>
    {
        public required Guid ActivityId { get; init; }
        public required Guid DocumentId { get; init; }
    }

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        : IQueryHandler<Query, Result<Entry[]>>
    {
        public async Task<Result<Entry[]>> Handle(Query request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(currentUser.TenantId))
            {
                return Result<Entry[]>.Failure("Unable to access activity history.");
            }

            var canAccess = await ActivityTemplateAccess.VisibleTemplate(
                    unitOfWork.DbContext, request.ActivityId, request.DocumentId, currentUser.TenantId)
                .AnyAsync(cancellationToken);
            if (!canAccess)
            {
                return Result<Entry[]>.Failure("Activity template not found.");
            }

            var db = unitOfWork.DbContext;
            var pqa = await db.ActivityPqaQueue.AsNoTracking().Where(e => e.ActivityId == request.ActivityId)
                .Include(e => e.Notes)
                .ToListAsync(cancellationToken);
            var qa1 = await db.ActivityQa1Queue.AsNoTracking().Where(e => e.ActivityId == request.ActivityId)
                .Include(e => e.Notes)
                .ToListAsync(cancellationToken);
            var qa2 = await db.ActivityQa2Queue.AsNoTracking().Where(e => e.ActivityId == request.ActivityId)
                .Include(e => e.Notes)
                .ToListAsync(cancellationToken);
            var escalation = await db.ActivityEscalationQueue.AsNoTracking().Where(e => e.ActivityId == request.ActivityId)
                .Include(e => e.Notes)
                .ToListAsync(cancellationToken);

            var entries = pqa.Select(e => new Entry("Provider QA", "Entered queue", e.CreatedBy, e.Created,
                    e.IsCompleted ? [] : Notes(e, isPqa: true)))
                .Concat(pqa.Where(e => e.IsCompleted).Select(e => Decision("Provider QA", e, isPqa: true)))
                .Concat(qa1.Where(HasHistory).Select(e => Decision("First pass", e)))
                .Concat(qa2.Where(HasHistory).Select(e => Decision("CFO QA", e, escalated: e.IsEscalated)))
                .Concat(escalation.Where(HasHistory).Select(e => Decision("Escalation", e)))
                .OrderBy(e => e.LastUpdated)
                // A return and the provider queue entry it creates can share the same save timestamp.
                .ThenBy(e => e.Outcome == "Returned" ? 0 : e.Outcome == "Entered queue" ? 1 : 2)
                .ThenBy(e => e.Stage switch
                {
                    "Provider QA" => 0,
                    "First pass" => 1,
                    "CFO QA" => 2,
                    "Escalation" => 3,
                    _ => throw new InvalidOperationException($"Unknown activity history stage: {e.Stage}")
                })
                .ToArray();

            return Result<Entry[]>.Success(entries);
        }

        private static bool HasHistory(ActivityQueueEntry entry) => entry.IsCompleted || entry.Notes.Count > 0;

        private static Entry Decision(string stage, ActivityQueueEntry entry, bool isPqa = false, bool escalated = false) =>
            new(stage, !entry.IsCompleted ? "In progress" : escalated ? "Escalated" : entry.IsAccepted ? "Accepted" : "Returned",
                entry.LastModifiedBy, entry.LastModified, Notes(entry, isPqa));

        private static Note[] Notes(ActivityQueueEntry entry, bool isPqa = false) =>
            entry.Notes.OrderBy(n => n.Created)
                .Select(n => new Note(n.Message, n.CreatedBy, n.Created,
                    isPqa ? "Provider QA note" : n.IsExternal ? "Message to provider" : "Internal note",
                    n.ReturnReason))
                .ToArray();
    }
}
