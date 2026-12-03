using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Common.Enums;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class SetUserStatus
{
    [RequestAuthorize(Policy = SecurityPolicies.Qa1)]
    public class Command : ICommand<Result>
    {
        public required string UserId { get; set; }
        public required UserStatus Status { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public bool ConfirmEmail { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.SetUserStatusAsync(
                request.UserId,
                request.Status,
                request.LockoutEnd,
                request.ConfirmEmail,
                cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.UserId).NotEmpty();
        }
    }
}
