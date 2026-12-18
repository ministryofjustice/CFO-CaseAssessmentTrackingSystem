using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.QualityAssurance.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.QualityAssurance.Queries;

public static class GetQa2EntryById
{
    [RequestAuthorize(Policy = SecurityPolicies.Qa2)]
    public class Query : IQuery<Result<EnrolmentQueueEntryDto>>
    {
        public Guid Id { get; set; }
        public UserProfile? CurrentUser { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork, IMapper mapper) : IQueryHandler<Query, Result<EnrolmentQueueEntryDto>>
    {
        public async Task<Result<EnrolmentQueueEntryDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var entryWithUser = await unitOfWork.DbContext.EnrolmentQa2Queue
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
                return Result<EnrolmentQueueEntryDto>.Failure("Not found");
            }

            var entry = mapper.Map<EnrolmentQueueEntryDto>(entryWithUser.Entry);
            entry.Qa1CompletedBy = entryWithUser.CreatedByDisplayName;

            return Result<EnrolmentQueueEntryDto>.Success(entry);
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
