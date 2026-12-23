using ApexCharts;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Locations.Queries.GetAll;
using Cfo.Cats.Application.Features.Participants.Commands;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Infrastructure.Constants;
using Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Services;
using Cfo.Cats.Server.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.DeliveryManagement.Pages;

public partial class EngagementsByLocation
{
    private bool _loading = true;
    private bool _downloading;
    private bool _visualMode = true;
    private bool _canFilterTenant;
    private bool _isTenantLevel;
    private string? _selectedTenantName;

    private IDictionary<int, string> _locations = new Dictionary<int, string>();
    private string[] _engagementTypes = [];
    private string[] _locationTypes = [];

    // Sentinel-backed filter selections: 0 / empty string represent "All".
    private int _selectedLocationId;
    private string _selectedEngagementType = string.Empty;
    private string _selectedLocationType = string.Empty;

    private EngagementsByLocationDto? _data;
    private MudTable<ParticipantEngagementDto> _table = null!;
    private int _currentTablePage;

    [Inject] private IParticipantDialogService ParticipantDialogService { get; set; } = null!;
    [Inject] private CatsSessionStorage SessionStorage { get; set; } = null!;

    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = null!;
    [CascadingParameter] public UserProfile CurrentUser { get; set; } = null!;
    [CascadingParameter(Name = "IsDarkMode")] private bool IsDarkMode { get; set; }

    private GetEngagementsByLocation.Query Query { get; set; } = new()
    {
        CurrentUser = new UserProfile
        {
            UserId = string.Empty,
            UserName = string.Empty,
            Email = string.Empty
        },
        Month = DateTime.Now.Month,
        Year = DateTime.Now.Year
    };

    private ApexChartOptions<EngagementLocationCategoryCountDto> _options = null!;

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthState;
        _canFilterTenant = (await AuthService.AuthorizeAsync(state.User, SecurityPolicies.UserHasAdditionalRoles)).Succeeded;

        // Support workers see only their own cases; senior/additional-roles users see the whole tenant.
        _isTenantLevel = _canFilterTenant;

        var locationsResult = await GetNewMediator().Send(new GetAllLocationsQuery
        {
            TenantId = CurrentUser.TenantId
        });

        _locations = locationsResult is { Succeeded: true, Data: not null }
            ? locationsResult.Data.ToDictionary(k => k.Id, e => e.Name)
            : new Dictionary<int, string>();

        Query = new GetEngagementsByLocation.Query
        {
            CurrentUser = CurrentUser,
            JustMyCases = _isTenantLevel is false,
            Month = DateTime.Now.Month,
            Year = DateTime.Now.Year
        };

        _options = BuildChartOptions();

        var typesResult = await GetNewMediator().Send(new GetEngagementTypes.Query { CurrentUser = CurrentUser });
        if (typesResult is { Succeeded: true, Data: not null })
        {
            _engagementTypes = typesResult.Data;
        }

        _locationTypes = LocationType.List.Select(l => l.Name).ToArray();

        var cached = await SessionStorage.GetAsync<EngagementsByLocationSessionData>();
        if (cached is { Succeeded: true, Data: { } sd })
        {
            _visualMode = sd.VisualMode;
            Query.Month = sd.Month;
            Query.Year = sd.Year;
            Query.EngagementType = string.IsNullOrEmpty(sd.EngagementType) ? null : sd.EngagementType;
            _selectedEngagementType = sd.EngagementType ?? string.Empty;
            Query.LocationType = string.IsNullOrEmpty(sd.LocationType) ? null : sd.LocationType;
            _selectedLocationType = sd.LocationType ?? string.Empty;

            if (sd.LocationId != 0 && sd.LocationName is not null)
            {
                _locations.TryAdd(sd.LocationId, sd.LocationName);
                _selectedLocationId = sd.LocationId;
                Query.LocationId = sd.LocationId;
            }

            if (_canFilterTenant && sd.TenantId is not null)
            {
                Query.TenantId = sd.TenantId;
                _selectedTenantName = sd.TenantName;
            }
        }

        await OnRefresh();
    }

    private ApexChartOptions<EngagementLocationCategoryCountDto> BuildChartOptions() => new()
    {
        Chart = new Chart 
        { 
            Stacked = true,
            Toolbar = new Toolbar
            {
                Show = true,
                Tools = new Tools
                {
                    Download = true,
                    Selection = false,
                    Zoom = false,
                    Zoomin = false,
                    Zoomout = false,
                    Pan = false,
                    Reset = false
                },
                Export = new ExportOptions
                {
                    Csv = new ExportCSV { Filename = "EngagementsByLocation-Chart" },
                    Png = new ExportPng { Filename = "EngagementsByLocation-Chart" },
                    Svg = new ExportSvg { Filename = "EngagementsByLocation-Chart" }
                }
            }
        },
        Legend = new Legend 
        { 
            Show = true, 
            ShowForSingleSeries = true,
            Position = LegendPosition.Top,
            HorizontalAlign = ApexCharts.Align.Center
        },
        Xaxis = new XAxis
        {
            Labels = new XAxisLabels
            {
                Rotate = -45,
                RotateAlways = true,
                Trim = false,
                MaxHeight = 200,
                OffsetY = 5
            }
        },
        Yaxis = [new YAxis { Min = 0, ForceNiceScale = true }],
        Responsive =
        [
            new()
            {
                Breakpoint = 768,
                Options = new ApexChartOptions<EngagementLocationCategoryCountDto>
                {
                    Legend = new Legend
                    {
                        Position = LegendPosition.Bottom
                    }
                }
            }
        ],
        Theme = new Theme { Mode = IsDarkMode ? Mode.Dark : Mode.Light }
    };

    private async Task OnRefresh()
    {
        // In table mode the MudTable's ServerData runs the (single) combined query; just reload it.
        // In visual mode there is no table, so run the query directly to populate the chart.
        if (_visualMode is false && _table is not null)
        {
            await _table.ReloadServerData();
            return;
        }

        try
        {
            _loading = true;
            StateHasChanged();

            Query.PageNumber = 1;
            var result = await GetNewMediator().Send(Query, ComponentCancellationToken);

            if (result is { Succeeded: true, Data: not null })
            {
                _data = result.Data;
            }
            else
            {
                _data = null;
                if (result?.ErrorMessage is not null)
                {
                    Snackbar.Add(result.ErrorMessage, Severity.Error);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Component disposed or navigated away; nothing to do.
        }
        finally
        {
            _loading = false;
            StateHasChanged();
        }
    }

    private async Task<TableData<ParticipantEngagementDto>> ServerReload(TableState state, CancellationToken cancellationToken)
    {
        Query.PageNumber = state.Page + 1;
        Query.PageSize = state.PageSize;
        Query.OrderBy = string.IsNullOrWhiteSpace(state.SortLabel) ? "EngagedOn" : state.SortLabel;
        Query.SortDirection = state.SortDirection == SortDirection.Descending
            ? nameof(SortDirection.Descending)
            : nameof(SortDirection.Ascending);

        try
        {
            var result = await GetNewMediator().Send(Query, cancellationToken);

            if (result is { Succeeded: true, Data: not null })
            {
                _data = result.Data;
                return new TableData<ParticipantEngagementDto>
                {
                    TotalItems = _data.Details.TotalItems,
                    Items = _data.Details.Items
                };
            }

            _data = null;
            if (result?.ErrorMessage is not null)
            {
                Snackbar.Add(result.ErrorMessage, Severity.Warning);
            }
        }
        catch (OperationCanceledException)
        {
            // Component disposed or navigated away; nothing to do.
        }

        return new TableData<ParticipantEngagementDto> { TotalItems = 0, Items = [] };
    }

    private IEnumerable<string> GetCategories() =>
        _data?.Records is null ? [] : _data.Records.Select(r => r.Category).Distinct().OrderBy(c => c, StringComparer.CurrentCulture);

    private IEnumerable<string> GetLocations() =>
        _data?.Records is null ? [] : _data.Records.Select(r => r.LocationName).Distinct().OrderBy(l => l, StringComparer.CurrentCulture);

    private EngagementLocationCategoryCountDto[] GetCategorySeriesItems(string category) =>
        GetLocations()
            .Select(location => _data!.Records.FirstOrDefault(r => r.Category == category && r.LocationName == location)
                ?? new EngagementLocationCategoryCountDto(location, category, 0))
            .ToArray();

    private async Task OnMonthChanged(int month)
    {
        Query.Month = month;
        _currentTablePage = 0;
        await SaveSessionState();
        await OnRefresh();
    }

    private async Task OnYearChanged(int year)
    {
        Query.Year = year;
        _currentTablePage = 0;
        await SaveSessionState();
        await OnRefresh();
    }

    private async Task OnLocationChanged(int locationId)
    {
        _selectedLocationId = locationId;
        Query.LocationId = locationId == 0 ? null : locationId;
        _currentTablePage = 0;
        await SaveSessionState();
        await OnRefresh();
    }

    private async Task ShowLocationDialog()
    {
        var location = await ParticipantDialogService.PromptForLocationAsync(CurrentUser, showAllOption: _selectedLocationId != 0);

        if (location is not null)
        {
            _locations[location.Id] = location.Name;
            await OnLocationChanged(location.Id);
        }
    }

    private async Task OnEngagementTypeChanged(string engagementType)
    {
        _selectedEngagementType = engagementType ?? string.Empty;
        Query.EngagementType = string.IsNullOrEmpty(engagementType) ? null : engagementType;
        _currentTablePage = 0;
        await SaveSessionState();
        await OnRefresh();
    }

    private async Task OnLocationTypeChanged(string locationType)
    {
        _selectedLocationType = locationType ?? string.Empty;
        Query.LocationType = string.IsNullOrEmpty(locationType) ? null : locationType;
        _currentTablePage = 0;
        await SaveSessionState();
        await OnRefresh();
    }

    private void OnPageChanged(int page) => _currentTablePage = page - 1;

    private async Task OnVisualModeChanged(bool value)
    {
        _visualMode = value;
        await SaveSessionState();
    }
    private async Task ShowTenantDialog()
    {
        var tenant = await ParticipantDialogService.PromptForTenantAsync(CurrentUser, showAllOption: !string.IsNullOrEmpty(Query.TenantId));

        if (tenant is not null)
        {
            Query.TenantId = string.IsNullOrEmpty(tenant.TenantId) ? null : tenant.TenantId;
            _selectedTenantName = string.IsNullOrEmpty(tenant.TenantId) ? null : tenant.DisplayName;
            _currentTablePage = 0;
            await SaveSessionState();
            await OnRefresh();
        }
    }

    private async Task OnExport()
    {
        try
        {
            _downloading = true;

            var exportQuery = new GetEngagementsByLocation.Query
            {
                CurrentUser = CurrentUser,
                JustMyCases = Query.JustMyCases,
                LocationId = Query.LocationId,
                EngagementType = Query.EngagementType,
                LocationType = Query.LocationType,
                TenantId = Query.TenantId,
                Month = Query.Month,
                Year = Query.Year,
                OrderBy = "EngagedOn",
                SortDirection = nameof(SortDirection.Descending)
            };

            var result = await GetNewMediator().Send(new ExportEngagementsByLocation.Command
            {
                Query = exportQuery
            });

            if (result.Succeeded)
            {
                Snackbar.Add(ConstantString.ExportSuccess, Severity.Info);
                return;
            }

            Snackbar.Add(result.ErrorMessage, Severity.Error);
        }
        catch
        {
            Snackbar.Add("An error occurred while generating your document.", Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private async Task ClearSearch()
    {
        _selectedEngagementType = string.Empty;
        _selectedLocationType = string.Empty;
        _selectedLocationId = 0;
        _selectedTenantName = null;

        Query.TenantId = null;
        Query.LocationId = null;
        Query.EngagementType = null;
        Query.LocationType = null;
        Query.Month = DateTime.Now.Month;
        Query.Year = DateTime.Now.Year;
        _currentTablePage = 0;

        await SaveSessionState();
        await OnRefresh();
    }
    private Task SaveSessionState()
    {
        var locationName = _selectedLocationId != 0 && _locations.TryGetValue(_selectedLocationId, out var name) ? name : null;
        return SessionStorage.SetAsync(EngagementsByLocationSessionData.FromState(
            _visualMode,
            Query.Month,
            Query.Year,
            Query.LocationId ?? 0,
            locationName,
            Query.EngagementType,
            Query.LocationType,
            Query.TenantId,
            _selectedTenantName));
    }

    private string GetSelectedLocationLabel()
        => _selectedLocationId != 0 && _locations.TryGetValue(_selectedLocationId, out var name)
            ? name
            : "All Locations";
}
