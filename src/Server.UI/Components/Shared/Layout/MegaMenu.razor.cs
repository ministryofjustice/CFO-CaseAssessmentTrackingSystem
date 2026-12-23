using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Commands;
using Cfo.Cats.Server.UI.Extensions;
using Cfo.Cats.Server.UI.Models.NavigationMenu;
using Cfo.Cats.Server.UI.Services;
using Cfo.Cats.Server.UI.Services.Navigation;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cfo.Cats.Server.UI.Components.Shared.Layout;

public partial class MegaMenu
{
    [Inject] private IAsyncMenuService MenuService { get; set; } = null!;
    [Inject] private IWorkspacePreferenceService WorkspacePreferenceService { get; set; } = null!;
    [Inject] private ILogger<MegaMenu> Logger { get; set; } = null!;

    [Inject] private IUsageTracker UsageTracker { get; set; } = null!;

    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = null!;

    [CascadingParameter] private UserProfile CurrentUser { get; set; } = null!;

    private NavigationMenuModel _menuModel = null!;
    private string? _defaultWorkspace;
    
    private bool _loaded;

    protected override async Task OnInitializedAsync()
    {
        await LoadMenuIfNeededAsync();
        WorkspacePreferenceService.OnWorkspacePreferenceChanged += OnWorkspacePreferenceChanged;
        await RefreshWorkspacePreferenceAsync();
    }

    private void OnWorkspacePreferenceChanged()
        => _ = InvokeAsync(RefreshWorkspacePreferenceAsync);

    private async Task LoadMenuIfNeededAsync()
    {
        if (!_loaded)
        {
            var state = await AuthState;
            _menuModel = await MenuService.GetFeaturesAsync(state.User);
            _loaded = true;
        }
    }

    private async Task RefreshWorkspacePreferenceAsync()
    {
        try
        {
            _defaultWorkspace = NormalizePath(await WorkspacePreferenceService.GetHomePageAsync());
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to refresh workspace preference");
        }
    }
    
    private async Task ToggleWorkspaceBookmark(string workspaceUrl)
    {
        var normalizedWorkspaceUrl = NormalizePath(workspaceUrl);
        var isCurrentDefault = string.Equals(_defaultWorkspace, normalizedWorkspaceUrl, StringComparison.OrdinalIgnoreCase);
        var newDefaultWorkspace = isCurrentDefault ? null : normalizedWorkspaceUrl;
        
        var result = await GetNewMediator().Send(new SetHomePage.Command
        {
            HomePage = newDefaultWorkspace
        });

        if (result.Succeeded)
        {
            _defaultWorkspace = newDefaultWorkspace;
            var message = newDefaultWorkspace != null 
                ? "Default workspace set" 
                : "Default workspace cleared";
            Snackbar.Add(message, Severity.Success);
            
            // Notify other components that the workspace preference changed
            WorkspacePreferenceService.NotifyWorkspacePreferenceChanged();
            
            await InvokeAsync(StateHasChanged);
        }
        else
        {
            Snackbar.Add(result.ErrorMessage, Severity.Error);
        }
    }

    private static string? NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var normalized = path.Trim();
        if (normalized.Length > 1)
        {
            normalized = normalized.TrimEnd('/');
        }

        return normalized;
    }

    private async Task RecordUsage(NavigationMenuItemLinkModel link)
    {
        if(link.Track)
        {
            await UsageTracker.TrackAsync("Navigation", link.DisplayText, CurrentUser, link.Href?.Left(256));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            WorkspacePreferenceService.OnWorkspacePreferenceChanged -= OnWorkspacePreferenceChanged;
        }

        base.Dispose(disposing);
    }
}
