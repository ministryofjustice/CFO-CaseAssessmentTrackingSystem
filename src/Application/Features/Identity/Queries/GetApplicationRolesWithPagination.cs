using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetApplicationRolesWithPagination
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsRead)]
    public class Query : PaginationFilter, IQuery<Result<PaginatedData<ApplicationRoleDto>>>;

    public class Handler(IIdentityService identityService) : IQueryHandler<Query, Result<PaginatedData<ApplicationRoleDto>>>
    {
        public async Task<Result<PaginatedData<ApplicationRoleDto>>> Handle(Query request, CancellationToken cancellationToken)
        {
            var rolesResult = await identityService.GetApplicationRolesAsync(cancellationToken);
            if (rolesResult.Succeeded is false || rolesResult.Data is null)
            {
                return Result<PaginatedData<ApplicationRoleDto>>.Failure(rolesResult.ErrorMessage);
            }

            IEnumerable<ApplicationRoleDto> filteredRoles = rolesResult.Data;

            if (string.IsNullOrWhiteSpace(request.Keyword) is false)
            {
                filteredRoles = filteredRoles.Where(role =>
                    role.Name.Contains(request.Keyword, StringComparison.OrdinalIgnoreCase) ||
                    (role.Description?.Contains(request.Keyword, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            filteredRoles = request.SortDirection.Equals("Descending", StringComparison.OrdinalIgnoreCase)
                ? request.OrderBy switch
                {
                    nameof(ApplicationRoleDto.RoleRank) => filteredRoles.OrderByDescending(x => x.RoleRank),
                    nameof(ApplicationRoleDto.Description) => filteredRoles.OrderByDescending(x => x.Description ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                    nameof(ApplicationRoleDto.NormalizedName) => filteredRoles.OrderByDescending(x => x.NormalizedName ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                    _ => filteredRoles.OrderByDescending(x => x.Name, StringComparer.OrdinalIgnoreCase)
                }
                : request.OrderBy switch
                {
                    nameof(ApplicationRoleDto.RoleRank) => filteredRoles.OrderBy(x => x.RoleRank),
                    nameof(ApplicationRoleDto.Description) => filteredRoles.OrderBy(x => x.Description ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                    nameof(ApplicationRoleDto.NormalizedName) => filteredRoles.OrderBy(x => x.NormalizedName ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                    _ => filteredRoles.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                };

            var filteredRolesList = filteredRoles.ToList();
            var totalItems = filteredRolesList.Count;
            var items = filteredRolesList
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            return new PaginatedData<ApplicationRoleDto>(items, totalItems, request.PageNumber, request.PageSize);
        }
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(r => r.PageNumber)
                .GreaterThan(0)
                .WithMessage(string.Format(ValidationConstants.PositiveNumberMessage, "Page Number"));

            RuleFor(r => r.PageSize)
                .GreaterThan(0)
                .LessThanOrEqualTo(1000)
                .WithMessage(ValidationConstants.MaximumPageSizeMessage);

            RuleFor(r => r.SortDirection)
                .Matches(ValidationConstants.SortDirection)
                .WithMessage(ValidationConstants.SortDirectionMessage);

            RuleFor(r => r.OrderBy)
                .Must(orderBy => orderBy is nameof(ApplicationRoleDto.Name) or nameof(ApplicationRoleDto.Description)
                    or nameof(ApplicationRoleDto.NormalizedName) or nameof(ApplicationRoleDto.RoleRank))
                .WithMessage("OrderBy must be a supported role property");
        }
    }
}
