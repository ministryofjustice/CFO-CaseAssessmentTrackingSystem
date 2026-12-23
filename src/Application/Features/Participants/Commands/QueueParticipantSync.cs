using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Participants.MessageBus;
using Cfo.Cats.Application.Outbox;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Participants.Commands;

public static class QueueParticipantSync
{
    [RequestAuthorize(Policy = SecurityPolicies.Qa1)]
    public class Command : ICommand<Result>
    {
        public required string ParticipantId { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            await unitOfWork.DbContext.InsertOutboxMessage(new SyncParticipantCommand(request.ParticipantId));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.ParticipantId)
                .NotEmpty()
                .Length(ValidationConstants.ParticipantIdLength)
                .Matches(ValidationConstants.AlphaNumeric)
                .WithMessage(string.Format(ValidationConstants.AlphaNumericMessage, "Participant Id"));
        }
    }
}
