using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Outbox;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Outbox.Commands;

public static class PublishIntegrationEvent
{
    [RequestAuthorize(Policy = SecurityPolicies.ServiceDeskManagement)]
    public class Command : ICommand<Result>
    {
        public string EventTypeName { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
    }

    public class Handler(IUnitOfWork unitOfWork) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var eventType = typeof(IntegrationEvent).Assembly.GetType(request.EventTypeName);
            if(eventType is null || typeof(IntegrationEvent).IsAssignableFrom(eventType) == false)
            {
                return Result.Failure(["Unknown integration event type."]);
            }

            object? message;
            try
            {
                message = JsonSerializer.Deserialize(request.PayloadJson, eventType);
            }
            catch (JsonException ex)
            {
                return Result.Failure([$"Invalid JSON payload: {ex.Message}"]);
            }

            if(message is null)
            {
                return Result.Failure(["Payload deserialized to null."]);
            }

            var insertMethod = typeof(OutboxExtensions)
                .GetMethod(nameof(OutboxExtensions.InsertOutboxMessage))
                ?.MakeGenericMethod(eventType);

            if(insertMethod is null)
            {
                return Result.Failure(["Could not locate outbox insertion method."]);
            }

            try
            {
                await (Task)insertMethod.Invoke(null, [unitOfWork.DbContext, message])!;
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                return Result.Failure([$"Failed to queue event: {ex.InnerException.Message}"]);
            }

            return Result.Success();
        }
    }

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.EventTypeName)
                .NotEmpty();

            RuleFor(x => x.PayloadJson)
                .NotEmpty();
        }
    }
}
