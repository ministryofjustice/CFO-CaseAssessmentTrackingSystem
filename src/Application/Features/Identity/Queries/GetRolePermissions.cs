using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetRolePermissions
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Query : IQuery<Result<List<PermissionModel>>>
    {
        public required string RoleId { get; set; }
    }

    public class Handler(IIdentityService identityService) : IQueryHandler<Query, Result<List<PermissionModel>>>
    {
        public async Task<Result<List<PermissionModel>>> Handle(Query request, CancellationToken cancellationToken)
            => await identityService.GetRolePermissionsAsync(request.RoleId, cancellationToken);
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator() => RuleFor(x => x.RoleId).NotEmpty();
    }
}
