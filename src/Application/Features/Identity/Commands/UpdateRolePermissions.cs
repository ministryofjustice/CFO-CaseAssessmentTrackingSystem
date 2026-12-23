using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class UpdateRolePermissions
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Command : ICommand<Result>
    {
        public required string RoleId { get; set; }
        public required List<PermissionModel> Permissions { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.UpdateRolePermissionsAsync(request.RoleId, request.Permissions, cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.RoleId).NotEmpty();
            RuleFor(x => x.Permissions).NotEmpty();
        }
    }
}
