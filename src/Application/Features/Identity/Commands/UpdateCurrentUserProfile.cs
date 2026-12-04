using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Commands;

public static class UpdateCurrentUserProfile
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Command : ICommand<Result>
    {
        public required string DisplayName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ProfilePictureDataUrl { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService)
        : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(currentUserService.UserId))
            {
                return Result.Failure("User is not authenticated");
            }

            var user = await unitOfWork.DbContext.Users
                .FirstOrDefaultAsync(x => x.Id == currentUserService.UserId, cancellationToken);

            if (user is null)
            {
                return Result.Failure("User not found");
            }

            user.DisplayName = request.DisplayName;
            user.PhoneNumber = request.PhoneNumber;
            user.ProfilePictureDataUrl = request.ProfilePictureDataUrl;
            user.PhoneNumberConfirmed = string.IsNullOrWhiteSpace(request.PhoneNumber) == false;

            return Result.Success();
        }
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.DisplayName)
                .NotEmpty()
                .MaximumLength(100)
                .Matches(ValidationConstants.NameCompliantWithDMS)
                .WithMessage(string.Format(ValidationConstants.NameCompliantWithDMSMessage, "Display Name"));

            RuleFor(x => x.PhoneNumber)
                .MaximumLength(20)
                .Matches(ValidationConstants.Numbers)
                .When(x => string.IsNullOrWhiteSpace(x.PhoneNumber) is false)
                .WithMessage(string.Format(ValidationConstants.NumbersMessage, "Phone Number"));
        }
    }
}
