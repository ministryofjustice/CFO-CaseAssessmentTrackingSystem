using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Activities.DTOs;
using Cfo.Cats.Application.Features.Activities.Commands;
using Cfo.Cats.Application.Features.Activities.Queries;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Application.Features.Locations.DTOs;
using Cfo.Cats.Application.Features.Tenants.Queries.GetAll;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Infrastructure.Constants;
using Cfo.Cats.Server.UI.Components.Identity;
using Cfo.Cats.Server.UI.Components.Locations;
using Cfo.Cats.Server.UI.Pages.Activities;
using Cfo.Cats.Server.UI.Pages.Activities.Components;
using Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Components;
using Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Services;
using Cfo.Cats.Server.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Pages;

public enum ActivitiesQuickFilter
{
    All,
    MyActivities,
    ReturnedToMe,
    ReturnedLast30Days,
    ApprovedLast30Days
}

public partial class Activities
{
    [Inject]
    public CatsSessionStorage SessionStorage { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthState { get; set; } = null!;

    [CascadingParameter]
    public UserProfile UserProfile { get; set; } = null!;

    private ActivityPaginationDto[] _data = [];
    private int _totalPages;
    private int _totalItems;

    private IDictionary<string, string> _users = new Dictionary<string, string>();
    private IDictionary<string, string> _tenants = new Dictionary<string, string>();

    private ActivitiesQuickFilter _currentFilter = ActivitiesQuickFilter.All;

    private bool Tabular { get; set; }

    private bool _downloading;

    private readonly HashSet<Guid> _expandedRows = [];

    private AllActivitiesWithPagination.Query Query { get; set; } = new()
    {
        UserProfile = null!,
        PageNumber = 1,
        PageSize = 10,
        OrderBy = "Created",
        SortDirection = "Descending"
    };

    protected override async Task OnInitializedAsync()
    {
        Query.UserProfile = UserProfile;

        var state = await AuthState;
        Query.IncludeInternalNotes = (await AuthService.AuthorizeAsync(state.User, SecurityPolicies.Internal)).Succeeded;

        var usersResult = await Service.Send(new GetVisibleUserSummaries.Query());
        _users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.ToDictionary(a => a.Id, e => e.DisplayName)
            : new Dictionary<string, string>();

        var tenantsResult = await Service.Send(new GetAllTenantsQuery
        {
            UserProfile = UserProfile
        });

        _tenants = tenantsResult is { Succeeded: true, Data: not null }
            ? tenantsResult.Data.ToDictionary(k => k.Id, k => k.Name)
            : new Dictionary<string, string>();

        if(UserProfile.AssignedRoles is [])
        {
            // follow participant screen logic and default to me if I am a support worker.
            Query.OwnerId = UserProfile.UserId;
            _currentFilter = ActivitiesQuickFilter.MyActivities;
        }

        var cached = await SessionStorage.GetAsync<ActivitiesSessionData>();

        if (cached is { Succeeded: true, Data: { } sd })
        {
            Query.TenantId = sd.TenantId;
            Query.OwnerId = sd.OwnerId;
            Query.LocationId = sd.LocationId;
            Query.LocationName = sd.LocationName;
            Query.Status = sd.Status;
            Query.TypeFilter = sd.TypeFilter;
            Query.CategoryFilter = sd.CategoryFilter;
            Query.ReturnedWithinDays = sd.ReturnedWithinDays;
            Query.ApprovedWithinDays = sd.ApprovedWithinDays;
            Query.Keyword = sd.Keyword;
            Query.OrderBy = sd.OrderBy ?? "Created";
            Query.SortDirection = sd.SortDirection ?? "Descending";
            Query.PageNumber = sd.PageNumber;
            Tabular = sd.Tabular;

            _currentFilter = ResolveQuickFilter(sd);
        }

        await OnRefresh();
    }

    private ActivitiesQuickFilter ResolveQuickFilter(ActivitiesSessionData sd)
        => sd switch
        {
            { ApprovedWithinDays: 30 } => ActivitiesQuickFilter.ApprovedLast30Days,
            { ReturnedWithinDays: 30 } => ActivitiesQuickFilter.ReturnedLast30Days,
            _ when sd.OwnerId == UserProfile.UserId && sd.Status == ActivityStatus.PendingStatus.Value => ActivitiesQuickFilter.ReturnedToMe,
            _ when sd.OwnerId == UserProfile.UserId => ActivitiesQuickFilter.MyActivities,
            _ => ActivitiesQuickFilter.All
        };

    private async Task OnRefresh()
    {
        Query.UserProfile = UserProfile;
        var result = await Service.Send(Query);

        if (result is { Succeeded: true, Data: not null })
        {
            _data = result.Data.Items.ToArray();
            _totalPages = result.Data.TotalPages;
            _totalItems = result.Data.TotalItems;
        }
        else
        {
            _data = [];
            _totalPages = 0;
            _totalItems = 0;
        }

        await SessionStorage.SetAsync(ActivitiesSessionData.FromQuery(Query, Tabular));
    }

    private async Task TabularChanged(bool? tabular)
    {
        Tabular = tabular.GetValueOrDefault();
        await OnRefresh();
    }

    private async Task OnExport()
    {
        try
        {
            _downloading = true;
            Query.UserProfile = UserProfile;

            var result = await Service.Send(new ExportActivities.Command()
            {
                Query = Query
            });

            if (result.Succeeded)
            {
                Snackbar.Add($"{ConstantString.ExportSuccess}", Severity.Info);
                return;
            }

            Snackbar.Add(result.ErrorMessage, Severity.Error);
        }
        catch
        {
            Snackbar.Add($"An error occurred while generating your document.", Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private bool IsExpanded(Guid activityId) => _expandedRows.Contains(activityId);

    private void ToggleExpanded(Guid activityId)
    {
        if (!_expandedRows.Add(activityId))
        {
            _expandedRows.Remove(activityId);
        }
    }

    private void ToggleExpansionPanel(Guid activityId, bool expanded)
    {
        if (expanded)
        {
            _expandedRows.Add(activityId);
        }
        else
        {
            _expandedRows.Remove(activityId);
        }
    }
    
    private async Task PageChanged(int page)
    {
        Query.PageNumber = page;
        await OnRefresh();
    }

    private async Task OnSearch(string? keyword)
    {
        Query.Keyword = keyword;
        Query.PageNumber = 1;
        await OnRefresh();
    }

    private async Task SortBy(string key)
    {
        if (Query.OrderBy == key)
        {
            Query.SortDirection = Query.SortDirection == "Ascending" ? "Descending" : "Ascending";
        }
        else
        {
            Query.OrderBy = key;
            Query.SortDirection = nameof(SortDirection.Descending);
        }
        await OnRefresh();
    }

    private async Task StatusChanged(ActivityStatus? status)
    {
        Query.Status = status?.Value;
        Query.PageNumber = 1;
        await OnRefresh();
    }

    private async Task ShowActivityTypeCategoryDialog()
    {
        var parameters = new DialogParameters<ActivityTypeCategoryFilterDialog>
        {
            { x => x.TypeFilter, Query.TypeFilter },
            { x => x.CategoryFilter, Query.CategoryFilter }
        };
        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Small, FullWidth = true };
        var dialog = await DialogService.ShowAsync<ActivityTypeCategoryFilterDialog>("Activity Filters", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: ActivityTypeCategorySelection selection })
        {
            Query.TypeFilter = selection.TypeFilter;
            Query.CategoryFilter = selection.CategoryFilter;
            Query.PageNumber = 1;
            await OnRefresh();
        }
    }

    private string GetActivityTypeFilterLabel()
    {
        if (Query.TypeFilter is not { } typeValue)
        {
            return "All Types";
        }

        var typeName = ActivityType.FromValue(typeValue).Name;
        return Query.CategoryFilter is { } categoryValue
            ? $"{typeName}: {ActivityCategory.FromValue(categoryValue).Name}"
            : typeName;
    }

    private async Task ShowSubmittedByDialog()
    {
        var parameters = new DialogParameters<SelectUserDialog> { { "CurrentUser", UserProfile }, { "ShowAllOption", !string.IsNullOrEmpty(Query.OwnerId) } };
        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Large, FullWidth = false };
        var dialog = await DialogService.ShowAsync<SelectUserDialog>("Select a user", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: SelectedUser user })
        {
            Query.OwnerId = string.IsNullOrEmpty(user.UserId) ? null : user.UserId;
            Query.PageNumber = 1;
            await OnRefresh();
        }
    }

    private async Task ShowTenantDialog()
    {
        var parameters = new DialogParameters<SelectTenantDialog> { { "CurrentUser", UserProfile }, { "ShowAllOption", !string.IsNullOrEmpty(Query.TenantId) } };
        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Large, FullWidth = false };
        var dialog = await DialogService.ShowAsync<SelectTenantDialog>("Select a tenant", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: SelectedTenant tenant })
        {
            Query.TenantId = string.IsNullOrEmpty(tenant.TenantId) ? null : tenant.TenantId;
            Query.PageNumber = 1;
            await OnRefresh();
        }
    }

    private async Task ShowSelectLocationDialog()
    {
        var parameters = new DialogParameters<SelectLocationDialog> { { "CurrentUser", UserProfile }, { "ShowAllOption", Query.LocationId.HasValue } };
        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Large, FullWidth = false };
        var dialog = await DialogService.ShowAsync<SelectLocationDialog>("Select a location", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: LocationDto location })
        {
            Query.LocationId = location.Id == 0 ? null : location.Id;
            Query.LocationName = location.Id == 0 ? null : location.Name;
            Query.PageNumber = 1;
            await OnRefresh();
        }
    }

    private async Task ApplyMyActivitiesFilter()
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.MyActivities;
        Query.OwnerId = UserProfile.UserId;
        await OnRefresh();
    }

    private async Task ApplyReturnedToMeFilter()
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.ReturnedToMe;
        Query.OwnerId = UserProfile.UserId;
        Query.Status = ActivityStatus.PendingStatus.Value;
        await OnRefresh();
    }

    private async Task ApplyReturnedWithinFilter(int days)
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.ReturnedLast30Days;
        Query.ReturnedWithinDays = days;
        await OnRefresh();
    }

    private async Task ApplyApprovedWithinFilter(int days)
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.ApprovedLast30Days;
        Query.ApprovedWithinDays = days;
        await OnRefresh();
    }

    private async Task ClearQuickFilter()
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.All;
        await OnRefresh();
    }

    private async Task ClearSearch()
    {
        ResetQuery();
        _currentFilter = ActivitiesQuickFilter.All;
        await OnRefresh();
    }

    private void ResetQuery()
    {
        Query.TenantId = null;
        Query.OwnerId = null;
        Query.LocationId = null;
        Query.LocationName = null;
        Query.Status = null;
        Query.TypeFilter = null;
        Query.CategoryFilter = null;
        Query.ReturnedWithinDays = null;
        Query.ApprovedWithinDays = null;
        Query.Keyword = null;
        Query.OrderBy = "Created";
        Query.SortDirection = nameof(SortDirection.Descending);
        Query.PageNumber = 1;
        Tabular = false;
    }

    private string GetCurrentFilterLabel()
        => _currentFilter switch
        {
            ActivitiesQuickFilter.MyActivities => "My Activities",
            ActivitiesQuickFilter.ReturnedToMe => "Returned to me",
            ActivitiesQuickFilter.ReturnedLast30Days => "Returns (Last 30 Days)",
            ActivitiesQuickFilter.ApprovedLast30Days => "Approved (Last 30 Days)",
            _ => "All"
        };

    private async Task ViewTemplate(ActivityPaginationDto activity)
    {
        if(activity.DocumentId is null)
        {
            Snackbar.Add("No template available for this activity.", Severity.Warning);
            return;
        }

        var parameters = new DialogParameters<ViewActivityTemplateDialog>
        {
            { x => x.DocumentId, activity.DocumentId.Value },
            { x => x.ActivityId, activity.ActivityId }
        };

        await DialogService.ShowAsync<ViewActivityTemplateDialog>($"{activity.Participant} {activity.ParticipantId}: {activity.Definition.Type.Name}", parameters, new DialogOptions
        {
            MaxWidth = MaxWidth.ExtraLarge,
            FullWidth = true,
            CloseButton = false
        });
    }

    private async Task EditActivity(ActivityPaginationDto activity)
    {
        var parameters = new DialogParameters<EditActivityDialog>
        {
            { x => x.ActivityId, activity.ActivityId }
        };

        var dialog = await DialogService.ShowAsync<EditActivityDialog>($"{activity.Participant} {activity.ParticipantId}: {activity.Definition.Type.Name}", parameters, new DialogOptions
        {
            MaxWidth = MaxWidth.Small,
            FullWidth = true,
            CloseButton = true
        });

        var result = await dialog.Result;

        if (result is { Canceled: false })
        {
            await OnRefresh();
        }
    }

    private void ViewParticipant(string participantId)
        => Navigation.NavigateTo($"/pages/workspace/participants/{participantId}?from=activities");
}
