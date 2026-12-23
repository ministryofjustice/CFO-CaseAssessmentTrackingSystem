using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetApplicationRoles
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsRead)]
    public class Query : IQuery<Result<ApplicationRoleDto[]>>;

    public class Handler(IIdentityService identityService) : IQueryHandler<Query, Result<ApplicationRoleDto[]>>
    {
        public async Task<Result<ApplicationRoleDto[]>> Handle(Query request, CancellationToken cancellationToken)
            => await identityService.GetApplicationRolesAsync(cancellationToken);
    }
}
