using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class DeleteRole
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Command : ICommand<Result>
    {
        public required string RoleId { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.DeleteRoleAsync(request.RoleId, cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator() => RuleFor(x => x.RoleId).NotEmpty();
    }
}
