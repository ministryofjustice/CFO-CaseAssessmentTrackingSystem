using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Commands;
using Cfo.Cats.Application.Features.Identity.Notifications.IdentityEvents;
using Cfo.Cats.Infrastructure.Services;
using Cfo.Cats.Server.UI.Services;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.MyArea.Pages;

public partial class PasswordReset
{
    private MudForm? _passwordForm;
    private bool _submitting;

    private ChangePasswordModel changePassword { get; } = new();

    [CascadingParameter]
    public UserProfile CurrentUser { get; set; } = null!;

    [Inject]
    public INetworkIpProvider NetworkIpProvider { get; set; } = null!;

    private async Task ChangePassword()
    {
        _submitting = true;
        try
        {
            await _passwordForm!.ValidateAsync();
            if (_passwordForm!.IsValid)
            {
                var result = await Service.Send(new ChangeOwnPassword.Command
                {
                    CurrentPassword = changePassword.CurrentPassword,
                    NewPassword = changePassword.NewPassword
                });

                if (result.Succeeded)
                {
                    await Service.Publish(IdentityAuditNotification.PasswordReset(CurrentUser.UserName!, NetworkIpProvider.IpAddress));
                    Snackbar.Add("Password changed successfully... Logging out", Severity.Info);
                    Navigation.NavigateTo(@IdentityComponentsEndpointRouteBuilderExtensions.Logout, true);
                }
                else
                {
                    Snackbar.Add(result.ErrorMessage, Severity.Error);
                }
            }
        }
        finally
        {
            _submitting = false;
        }
    }

}