using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Infrastructure.Constants;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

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
        var user = await Service.Users
            .AsNoTracking()
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(u => u.Id == claimsProfile.UserId);
        Model = user is null ? claimsProfile : MapToUserProfile(user, claimsProfile);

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
                var user = await Service.Users.FirstOrDefaultAsync(u => u.Id == Model!.UserId);
                if (user is null)
                {
                    Snackbar.Add("Unable to load current user.", Severity.Error);
                    return;
                }

                user!.PhoneNumber = Model!.PhoneNumber;
                user.DisplayName = Model.DisplayName;
                user.ProfilePictureDataUrl = Model.ProfilePictureDataUrl;
                var result = await Service.UpdateAsync(user);
                if (result.Succeeded)
                {
                    Snackbar.Add($"{ConstantString.UpdateSuccess}", Severity.Info);
                }
                else
                {
                    Snackbar.Add($"{string.Join(",", result.Errors.Select(x => x.Description))}", Severity.Error);
                }
            }
        }
        finally
        {
            _submitting = false;
        }
    }

    private static UserProfile MapToUserProfile(ApplicationUser user, UserProfile fallback)
        => new()
        {
            UserId = user.Id,
            UserName = user.UserName ?? fallback.UserName,
            Email = user.Email ?? fallback.Email,
            DisplayName = user.DisplayName,
            PhoneNumber = user.PhoneNumber,
            ProfilePictureDataUrl = user.ProfilePictureDataUrl,
            SuperiorId = user.SuperiorId,
            SuperiorName = user.Superior?.DisplayName ?? fallback.SuperiorName,
            TenantId = user.TenantId,
            TenantName = user.Tenant?.Name ?? fallback.TenantName,
            AssignedRoles = user.UserRoles.Select(x => x.Role.Name).Where(x => x is not null).Select(x => x!).ToArray(),
            DefaultRole = user.UserRoles.Select(x => x.Role.Name).FirstOrDefault(x => x is not null),
            Contracts = fallback.Contracts,
            Provider = fallback.Provider,
            Status = user.Status,
            IsInternalUser = fallback.IsInternalUser
        };
}
