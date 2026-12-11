using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetCurrentUserProfile
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<UserProfile>>;

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService)
        : IQueryHandler<Query, Result<UserProfile>>
    {
        public async Task<Result<UserProfile>> Handle(Query request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(currentUserService.UserId))
            {
                return Result<UserProfile>.Failure("User is not authenticated");
            }

            var user = await unitOfWork.DbContext.Users
                .AsNoTracking()
                .Include(x => x.Tenant)
                .Include(x => x.Superior)
                .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == currentUserService.UserId, cancellationToken);

            if (user is null)
            {
                return Result<UserProfile>.Failure("User not found");
            }

            var profile = new UserProfile
            {
                UserId = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                PhoneNumber = user.PhoneNumber,
                ProfilePictureDataUrl = user.ProfilePictureDataUrl,
                SuperiorId = user.SuperiorId,
                SuperiorName = user.Superior?.DisplayName,
                TenantId = user.TenantId,
                TenantName = user.Tenant?.Name,
                AssignedRoles = user.UserRoles
                    .Select(x => x.Role.Name)
                    .Where(x => x is not null)
                    .Select(x => x!)
                    .ToArray(),
                DefaultRole = user.UserRoles.Select(x => x.Role.Name).FirstOrDefault(x => x is not null),
                Status = user.Status,
                IsInternalUser = UserProfile.IsInternalEmail(user.Email),
                Contracts = []
            };

            return Result<UserProfile>.Success(profile);
        }
    }
}
