using Cfo.Cats.Application.Features.Tenants.DTOs;
using Cfo.Cats.Application.Common.Interfaces.MultiTenant;

namespace Cfo.Cats.Application.Features.Tenants.Queries.GetAll;

public class GetAllTenantsQueryHandler : IQueryHandler<GetAllTenantsQuery, Result<IEnumerable<TenantDto>>>
{
    private readonly ITenantService _tenantService;

    public GetAllTenantsQueryHandler(ITenantService tenantService) => _tenantService = tenantService;

    public Task<Result<IEnumerable<TenantDto>>> Handle(
        GetAllTenantsQuery request,
        CancellationToken cancellationToken
    )
    {
        IEnumerable<TenantDto> data = [];
        if (string.IsNullOrWhiteSpace(request.UserProfile?.TenantId) is false)
        {
            data = _tenantService.GetVisibleTenants(request.UserProfile.TenantId);
        }
        
        return Task.FromResult(Result<IEnumerable<TenantDto>>.Success(data));
        
    }
}