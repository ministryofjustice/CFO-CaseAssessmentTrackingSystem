using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Commands;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Infrastructure.Constants;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.MyArea.Pages;

public partial class Profile
{
    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = null!;
    
    public string Title { get; set; } = "Profile";
    private MudForm? _form;

    private bool _submitting;
    
    private UserProfile? Model { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthState;
        var claimsProfile = state.User.GetUserProfileFromClaim();
        var result = await GetNewMediator().Send(new GetCurrentUserProfile.Query());
        Model = result is { Succeeded: true, Data: not null } ? result.Data : claimsProfile;

        await base.OnInitializedAsync();
    }

    private async Task Submit()
    {
        _submitting = true;
        try
        {
            await _form!.ValidateAsync();
            if (_form.IsValid)
            {
                var result = await GetNewMediator().Send(new UpdateCurrentUserProfile.Command
                {
                    DisplayName = Model!.DisplayName ?? string.Empty,
                    PhoneNumber = Model.PhoneNumber,
                    ProfilePictureDataUrl = Model.ProfilePictureDataUrl
                });

                if (result.Succeeded)
                {
                    Snackbar.Add($"{ConstantString.UpdateSuccess}", Severity.Info);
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
