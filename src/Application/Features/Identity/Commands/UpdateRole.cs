using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class UpdateRole
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Command : ICommand<Result>
    {
        public required ApplicationRoleDto Role { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.UpdateRoleAsync(request.Role, cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Role).NotNull();
            RuleFor(x => x.Role.Id).NotEmpty();
            RuleFor(x => x.Role.Name)
                .NotEmpty()
                .MaximumLength(50);
            RuleFor(x => x.Role.Description)
                .NotEmpty()
                .MaximumLength(200);
        }
    }
}
