using Cfo.Cats.Application.Features.Locations.DTOs;
using Cfo.Cats.Application.Common.Interfaces.Locations;

namespace Cfo.Cats.Application.Features.Locations.Queries.GetAll;

public class GetAllLocationsQueryHandler(ILocationService locationService)
    : IQueryHandler<GetAllLocationsQuery, Result<LocationDto[]>>
{
    public Task<Result<LocationDto[]>> Handle(GetAllLocationsQuery request, CancellationToken cancellationToken)
    {
        IEnumerable<LocationDto> data = [];

        if (string.IsNullOrWhiteSpace(request.TenantId) is false)
        {
            data = locationService.GetVisibleLocations(request.TenantId);
        }
        else if (string.IsNullOrWhiteSpace(request.UserProfile?.TenantId) is false)
        {
            data = locationService.GetVisibleLocations(request.UserProfile.TenantId);
        }

        if (request.LocationType is not null)
        {
            data = data.Where(x => x.LocationType == request.LocationType);
        }

        return Task.FromResult(Result<LocationDto[]>.Success(data.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray()));
    }
}