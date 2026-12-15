using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.QualityAssurance.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.QualityAssurance.Queries;

public static class GetServiceDeskProcessedToday
{
    [RequestAuthorize(Roles = $"{RoleNames.QAOfficer}, {RoleNames.QAManager}, {RoleNames.QASupportManager}, {RoleNames.SMT}, {RoleNames.SystemSupport}")]
    public class Query : IQuery<Result<ServiceDeskProcessedTodayDto>>
    {
        public required UserProfile CurrentUser { get; init; }
    }

    public class Handler(IUnitOfWork unitOfWork, IDateTime dateTime) : IQueryHandler<Query, Result<ServiceDeskProcessedTodayDto>>
    {
        public async Task<Result<ServiceDeskProcessedTodayDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var tenantId = request.CurrentUser.TenantId!;
            var userId = request.CurrentUser.UserId;
            var db = unitOfWork.DbContext;
            var start = dateTime.Now.Date;
            var end = start.AddDays(1);

            // Escalations record the processing user in LastModifiedBy, consistent with the QA officer stats.
            var dto = new ServiceDeskProcessedTodayDto
            {
                EnrolmentQa1 = await Count(db.EnrolmentQa1Queue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.OwnerId), userId, cancellationToken),
                EnrolmentQa2 = await Count(db.EnrolmentQa2Queue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.OwnerId), userId, cancellationToken),
                EnrolmentEscalation = await Count(db.EnrolmentEscalationQueue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.LastModifiedBy), userId, cancellationToken),
                ActivityQa1 = await Count(db.ActivityQa1Queue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.OwnerId), userId, cancellationToken),
                ActivityQa2 = await Count(db.ActivityQa2Queue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.OwnerId), userId, cancellationToken),
                ActivityEscalation = await Count(db.ActivityEscalationQueue
                    .Where(x => x.IsCompleted && x.TenantId.StartsWith(tenantId) && x.LastModified >= start && x.LastModified < end)
                    .Select(x => x.LastModifiedBy), userId, cancellationToken)
            };

            return Result<ServiceDeskProcessedTodayDto>.Success(dto);
        }

        private static async Task<ProcessedCountDto> Count(IQueryable<string?> processedBy, string userId, CancellationToken cancellationToken)
        {
            var result = await processedBy
                .GroupBy(_ => 1)
                .Select(g => new ProcessedCountDto
                {
                    Team = g.Count(),
                    Mine = g.Count(o => o == userId)
                })
                .FirstOrDefaultAsync(cancellationToken);

            return result ?? new ProcessedCountDto();
        }
    }
}
