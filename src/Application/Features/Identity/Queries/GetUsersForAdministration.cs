using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Identity.Queries;

public static class GetUsersForAdministration
{
    [RequestAuthorize(Policy = SecurityPolicies.SystemFunctionsRead)]
    public class Query : IQuery<Result<PaginatedData<ApplicationUserDto>>>
    {
        public string? SearchString { get; set; }
        public string? TenantId { get; set; }
        public string? RoleName { get; set; }
        public UserStatus? Status { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUserService, IMapper mapper)
        : IQueryHandler<Query, Result<PaginatedData<ApplicationUserDto>>>
    {
        public async Task<Result<PaginatedData<ApplicationUserDto>>> Handle(Query request, CancellationToken cancellationToken)
        {
            if(string.IsNullOrWhiteSpace(currentUserService.TenantId))
            {
                return Result<PaginatedData<ApplicationUserDto>>.Success(new PaginatedData<ApplicationUserDto>([], 0, request.PageNumber, request.PageSize));
            }

            var search = string.IsNullOrWhiteSpace(request.SearchString) ? null : request.SearchString.Trim();

            var query = unitOfWork.DbContext.Users
                .AsNoTracking()
                .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
                .Include(x => x.Superior)
                .Include(x => x.Tenant)
                .Where(x => x.TenantId != null && x.TenantId.StartsWith(currentUserService.TenantId!))
                .Where(x => search == null
                            || x.UserName!.Contains(search)
                            || x.Email!.Contains(search)
                            || x.DisplayName!.Contains(search)
                            || x.PhoneNumber!.Contains(search))
                .Where(x => request.RoleName == null || x.UserRoles.Any(role => role.Role.Name == request.RoleName))
                .Where(x => request.TenantId == null || x.TenantId == request.TenantId)
                .Where(x => request.Status == null || x.Status == request.Status);

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(x => x.Email)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ProjectTo<ApplicationUserDto>(mapper.ConfigurationProvider)
                .ToListAsync(cancellationToken);

            return Result<PaginatedData<ApplicationUserDto>>.Success(new PaginatedData<ApplicationUserDto>(items, total, request.PageNumber, request.PageSize));
        }
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThan(0)
                .WithMessage(string.Format(ValidationConstants.PositiveNumberMessage, "Page Number"));

            RuleFor(x => x.PageSize)
                .GreaterThan(0)
                .LessThanOrEqualTo(1000)
                .WithMessage(string.Format(ValidationConstants.MaximumPageSizeMessage, "Page Size"));

            RuleFor(x => x.SearchString)
                .Matches(ValidationConstants.Keyword)
                .When(x => string.IsNullOrWhiteSpace(x.SearchString) is false)
                .WithMessage(string.Format(ValidationConstants.KeywordMessage, "Search String"));
        }
    }
}
