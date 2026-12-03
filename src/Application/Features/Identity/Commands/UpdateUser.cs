using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class UpdateUser
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsWrite)]
    public class Command : ICommand<Result>
    {
        public required ApplicationUserDto User { get; set; }
    }

    public class Handler(IIdentityService identityService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            => await identityService.UpdateUserAsync(request.User, cancellationToken);
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator(IValidator<ApplicationUserDto> userValidator)
        {
            RuleFor(x => x.User)
                .NotNull()
                .SetValidator(userValidator);
        }
    }
}
