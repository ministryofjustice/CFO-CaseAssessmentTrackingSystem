using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetVisibleUsers
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<ApplicationUserDto[]>>;

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService, IMapper mapper)
        : IQueryHandler<Query, Result<ApplicationUserDto[]>>
    {
        public async Task<Result<ApplicationUserDto[]>> Handle(Query request, CancellationToken cancellationToken)
        {
            if(string.IsNullOrWhiteSpace(currentUserService.TenantId))
            {
                return Result<ApplicationUserDto[]>.Success([]);
            }

            var users = await unitOfWork.DbContext.Users
                .AsNoTracking()
                .Where(x => x.TenantId != null && x.TenantId.StartsWith(currentUserService.TenantId!))
                .OrderBy(x => x.UserName)
                .ProjectTo<ApplicationUserDto>(mapper.ConfigurationProvider)
                .ToArrayAsync(cancellationToken);

            return Result<ApplicationUserDto[]>.Success(users);
        }
    }
}
