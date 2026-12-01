using Cfo.Cats.Application.Features.Locations.Queries.GetAll;
using Cfo.Cats.Application.Features.Locations.DTOs;

namespace Cfo.Cats.Server.UI.Components.Autocompletes;

public class LocationAutoComplete : MudAutocomplete<LocationDto>
{
    [Inject]
    private IMediator Mediator { get; set; } = null!;

    [Parameter]
    [EditorRequired]
    public string TenantId { get; set; } = null!;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        SearchFunc = SearchLocations;
        Clearable = true;
        Dense = true;
        ResetValueOnEmptyText = true;
        ShowProgressIndicator = true;
        return base.SetParametersAsync(parameters);
    }

    private async Task<IEnumerable<LocationDto>> SearchLocations(string? arg1, CancellationToken token)
    {
        var result = await Mediator.Send(
            new GetAllLocationsQuery
            {
                TenantId = TenantId
            },
            token);

        if (result is { Succeeded: false } || result.Data is null)
        {
            return [];
        }

        var locations = result.Data.AsEnumerable();

        if (string.IsNullOrEmpty(arg1)) 
        {
            return locations;
        }

        return locations.Where(t => t.Name.Contains(arg1, StringComparison.OrdinalIgnoreCase));
    }
}