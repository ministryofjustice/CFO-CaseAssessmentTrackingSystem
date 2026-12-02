using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Application.Features.Tenants.Queries.GetAll;
using Cfo.Cats.Server.UI.Components.Identity;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.DeliveryManagement.Components;

/// <summary>
/// Tenant + user drill-down selectors for the Provider workspace dashboards, following the same
/// dialogue-driven pattern as the Participants list. Rendered only for staff who may filter; the user
/// picker is scoped to the selected tenant so drilling down narrows the choices.
/// </summary>
public partial class ProviderDashboardFilter
{
    [Inject]
    private IMediator Mediator { get; set; } = null!;

    [Parameter, EditorRequired]
    public UserProfile CurrentUser { get; set; } = null!;

    [Parameter]
    public string? SelectedTenantId { get; set; }

    [Parameter]
    public string? SelectedUserId { get; set; }

    [Parameter]
    public EventCallback<string?> TenantSelected { get; set; }

    [Parameter]
    public EventCallback<string?> UserSelected { get; set; }

    [Parameter]
    public EventCallback ClearRequested { get; set; }

    [Parameter]
    public bool ShowUser { get; set; }= true;

    /// <summary>
    /// Hide the built-in clear button when the host page provides its own "clear all" button.
    /// </summary>
    [Parameter]
    public bool ShowClear { get; set; } = true;

    private IDictionary<string, string> _users = new Dictionary<string, string>();
    private IDictionary<string, string> _tenants = new Dictionary<string, string>();

    private string TenantLabel =>
        string.IsNullOrEmpty(SelectedTenantId)
            ? "All Tenants"
            : _tenants.TryGetValue(SelectedTenantId, out var name) ? name : SelectedTenantId;

    private string UserLabel =>
        string.IsNullOrEmpty(SelectedUserId)
            ? "All Users"
            : _users.TryGetValue(SelectedUserId, out var name) ? name : SelectedUserId;

    protected override async Task OnInitializedAsync()
    {
        var usersResult = await Mediator.Send(new GetVisibleUserSummaries.Query());
        _users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.ToDictionary(a => a.Id, e => e.DisplayName)
            : new Dictionary<string, string>();

        var result = await Mediator.Send(new GetAllTenantsQuery
        {
            UserProfile = CurrentUser
        });

        _tenants = result is { Succeeded: true, Data: not null }
            ? result.Data.ToDictionary(k => k.Id, k => k.Name)
            : new Dictionary<string, string>();
    }

    private async Task ShowTenantDialog()
    {
        var parameters = new DialogParameters<SelectTenantDialog>
        {
            { "CurrentUser", CurrentUser },
            { "ShowAllOption", !string.IsNullOrEmpty(SelectedTenantId) }
        };

        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Large, FullWidth = false };
        var dialog = await DialogService.ShowAsync<SelectTenantDialog>("Select a tenant", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: SelectedTenant tenant })
        {
            await TenantSelected.InvokeAsync(string.IsNullOrEmpty(tenant.TenantId) ? null : tenant.TenantId);
        }
    }

    private async Task ShowUserDialog()
    {
        var parameters = new DialogParameters<SelectUserDialog>
        {
            { "CurrentUser", GetEffectiveUserProfile() },
            { "ShowAllOption", !string.IsNullOrEmpty(SelectedUserId) }
        };

        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Large, FullWidth = false };
        var dialog = await DialogService.ShowAsync<SelectUserDialog>("Select a user", parameters, options);
        var result = await dialog.Result;

        if (result is { Canceled: false, Data: SelectedUser user })
        {
            await UserSelected.InvokeAsync(string.IsNullOrEmpty(user.UserId) ? null : user.UserId);
        }
    }

    private Task ClearFilter() => ClearRequested.InvokeAsync();

    /// <summary>
    /// Returns a profile scoped to the selected tenant so the user picker only lists users within
    /// the tenant the senior has drilled into. Falls back to the current user for their own tenant.
    /// </summary>
    private UserProfile GetEffectiveUserProfile()
    {
        if (string.IsNullOrEmpty(SelectedTenantId) || SelectedTenantId == CurrentUser.TenantId)
        {
            return CurrentUser;
        }

        return new UserProfile
        {
            UserId = CurrentUser.UserId,
            UserName = CurrentUser.UserName,
            Email = CurrentUser.Email,
            DisplayName = CurrentUser.DisplayName,
            PhoneNumber = CurrentUser.PhoneNumber,
            TenantId = SelectedTenantId,
            TenantName = CurrentUser.TenantName,
            AssignedRoles = CurrentUser.AssignedRoles,
            DefaultRole = CurrentUser.DefaultRole,
            Contracts = CurrentUser.Contracts,
            Status = CurrentUser.Status,
            Provider = CurrentUser.Provider,
            SuperiorName = CurrentUser.SuperiorName,
            SuperiorId = CurrentUser.SuperiorId,
            ProfilePictureDataUrl = CurrentUser.ProfilePictureDataUrl
        };
    }
}
