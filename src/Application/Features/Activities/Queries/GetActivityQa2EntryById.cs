using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Activities.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Activities.Queries;

public static class GetActivityQa2EntryById
{
    [RequestAuthorize(Policy = SecurityPolicies.Qa2)]
    public class Query : IQuery<Result<ActivityQueueEntryDto>>
    {
        public Guid Id { get; set; }
        public UserProfile? CurrentUser { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork, IMapper mapper) : IQueryHandler<Query, Result<ActivityQueueEntryDto>>
    {
        public async Task<Result<ActivityQueueEntryDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var entryWithUser = await unitOfWork.DbContext.ActivityQa2Queue
                .Where(a => a.Id == request.Id && a.TenantId.StartsWith(request.CurrentUser!.TenantId!))
                .Join(
                    unitOfWork.DbContext.Users,
                    q => q.CreatedBy,
                    u => u.Id,
                    (q, u) => new
                    {
                        Entry = q,
                        CreatedByDisplayName = u.DisplayName
                    })
                .FirstOrDefaultAsync(cancellationToken);

            if (entryWithUser == null)
            {
                return Result<ActivityQueueEntryDto>.Failure("Not found");
            }

            var entry = mapper.Map<ActivityQueueEntryDto>(entryWithUser.Entry);
            entry.Qa1CompletedBy = entryWithUser.CreatedByDisplayName;

            return Result<ActivityQueueEntryDto>.Success(entry);
        }
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator() =>
            RuleFor(r => r.Id)
                .NotEmpty()
                .WithMessage(string.Format(ValidationConstants.GuidMessage, "Id"));
    }
}
