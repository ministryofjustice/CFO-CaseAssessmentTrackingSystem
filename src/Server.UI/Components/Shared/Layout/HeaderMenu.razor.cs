using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Commands;
using Cfo.Cats.Server.UI.Services;

namespace Cfo.Cats.Server.UI.Components.Shared.Layout;

public partial class HeaderMenu
{
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private INotificationService NotificationService { get; set; } = null!;
    [Inject] private IWorkspacePreferenceService WorkspacePreferenceService { get; set; } = null!;
    
    [CascadingParameter]
    public UserProfile CurrentUser { get; set; } = null!;

    
    private readonly string _homePageUrl = "/";
    private int _notifications;

    protected override async Task OnInitializedAsync()
    {   
        _notifications = await NotificationService.GetNotificationCount(CurrentUser.UserId);
        
        NotificationService.OnRefreshed += OnNotificationsRefreshed;

        await base.OnInitializedAsync();
    }

    private void OnNotificationsRefreshed()
        => _ = InvokeAsync(async () =>
        {
            _notifications = await NotificationService.GetNotificationCount(CurrentUser.UserId);
            StateHasChanged();
        });

    private async Task SetHomePage()
    {
        var currentPath = NavigationManager.ToAbsoluteUri(NavigationManager.Uri).AbsolutePath;
        var homePage = string.IsNullOrWhiteSpace(currentPath) ? "/" : currentPath;

        var result = await GetNewMediator().Send(new SetHomePage.Command
        {
            HomePage = homePage
        });

        if (result.Succeeded)
        {
            WorkspacePreferenceService.NotifyWorkspacePreferenceChanged();
            Snackbar.Add("Default page updated", Severity.Success);
            return;
        }

        Snackbar.Add(result.ErrorMessage, Severity.Error);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            NotificationService.OnRefreshed -= OnNotificationsRefreshed;
        }

        base.Dispose(disposing);
    }
}
