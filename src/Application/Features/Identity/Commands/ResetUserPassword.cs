using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class ResetUserPassword
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Command : ICommand<Result>
    {
        public required string UserId { get; set; }
        public required string Password { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.ResetPasswordAsync(request.UserId, request.Password, cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.UserId).NotEmpty();
            RuleFor(x => x.Password).NotEmpty();
        }
    }
}
