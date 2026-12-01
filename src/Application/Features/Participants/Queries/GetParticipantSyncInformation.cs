using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Participants.Queries;

public static class GetParticipantSyncInformation
{
    [RequestAuthorize(Policy = SecurityPolicies.ServiceDeskSyncInformation)]
    public class Query : IQuery<Result<ParticipantSyncRecordDto[]>>
    {
        public required UserProfile CurrentUser { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork) : IQueryHandler<Query, Result<ParticipantSyncRecordDto[]>>
    {
        public async Task<Result<ParticipantSyncRecordDto[]>> Handle(Query request, CancellationToken cancellationToken)
        {
            var records = await unitOfWork.DbContext.Participants
                .AsNoTracking()
                .Where(p => p.LastSyncDate.HasValue)
                .Where(p => p.CurrentLocation.Tenants.Any(t => t.Id.StartsWith(request.CurrentUser.TenantId!)))
                .GroupBy(p => p.LastSyncDate!.Value.Date)
                .OrderByDescending(g => g.Key)
                .Select(g => new ParticipantSyncRecordDto(g.Key, g.Count()))
                .ToArrayAsync(cancellationToken);

            return Result<ParticipantSyncRecordDto[]>.Success(records);
        }
    }
}
