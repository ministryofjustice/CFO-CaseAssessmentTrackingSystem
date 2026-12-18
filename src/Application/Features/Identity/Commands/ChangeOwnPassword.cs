using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class ChangeOwnPassword
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Command : ICommand<Result>
    {
        public required string CurrentPassword { get; set; }
        public required string NewPassword { get; set; }
    }

    public class Handler(IIdentityService identityService, ICurrentUserService currentUserService)
        : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(currentUserService.UserId))
            {
                return Result.Failure("User is not authenticated");
            }

            return await identityService.ChangePasswordAsync(
                currentUserService.UserId,
                request.CurrentPassword,
                request.NewPassword,
                cancellationToken);
        }
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty();
            RuleFor(x => x.NewPassword).NotEmpty();
        }
    }
}
