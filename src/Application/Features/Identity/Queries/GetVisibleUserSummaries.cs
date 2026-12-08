using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetVisibleUserSummaries
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<ApplicationUserSummaryDto[]>>;

    public class Handler(IUserService userService, ICurrentUserService currentUserService)
        : IQueryHandler<Query, Result<ApplicationUserSummaryDto[]>>
    {
        public Task<Result<ApplicationUserSummaryDto[]>> Handle(Query request, CancellationToken cancellationToken)
        {
            if(string.IsNullOrWhiteSpace(currentUserService.TenantId))
            {
                return Task.FromResult(Result<ApplicationUserSummaryDto[]>.Success([]));
            }

            var users = userService.Summaries
                .Where(x => x.TenantId != null && x.TenantId.StartsWith(currentUserService.TenantId!, StringComparison.Ordinal))
                .OrderBy(x => x.UserName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return Task.FromResult(Result<ApplicationUserSummaryDto[]>.Success(users));
        }
    }
}
