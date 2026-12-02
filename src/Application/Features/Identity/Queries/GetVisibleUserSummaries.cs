using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetVisibleUserSummaries
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<ApplicationUserSummaryDto[]>>;

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService, IMapper mapper)
        : IQueryHandler<Query, Result<ApplicationUserSummaryDto[]>>
    {
        public async Task<Result<ApplicationUserSummaryDto[]>> Handle(Query request, CancellationToken cancellationToken)
        {
            if(string.IsNullOrWhiteSpace(currentUserService.TenantId))
            {
                return Result<ApplicationUserSummaryDto[]>.Success([]);
            }

            var users = await unitOfWork.DbContext.Users
                .AsNoTracking()
                .Where(x => x.TenantId != null && x.TenantId.StartsWith(currentUserService.TenantId!))
                .OrderBy(x => x.UserName)
                .ProjectTo<ApplicationUserSummaryDto>(mapper.ConfigurationProvider)
                .ToArrayAsync(cancellationToken);

            return Result<ApplicationUserSummaryDto[]>.Success(users);
        }
    }
}
