using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetCurrentUserHomePage
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<string?>>;

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService)
        : IQueryHandler<Query, Result<string?>>
    {
        public async Task<Result<string?>> Handle(Query request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(currentUserService.UserId))
            {
                return Result<string?>.Failure("User is not authenticated");
            }

            var homePage = await unitOfWork.DbContext.Users
                .AsNoTracking()
                .Where(x => x.Id == currentUserService.UserId)
                .Select(x => x.HomePage)
                .FirstOrDefaultAsync(cancellationToken);

            return Result<string?>.Success(homePage);
        }
    }
}
