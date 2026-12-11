using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Commands;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Administration.Components.Users;

public partial class ResetPasswordDialog
{
    private bool _loading;
    private bool _isPasswordFieldDisabled = true;
    private List<KeyValuePair<char, string>> _pronunciation = [];
    private bool _expanded;
    private bool _passwordReset;
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [EditorRequired] [Parameter] public ResetPasswordFormModel Model { get; set; } = null!;
    private MudForm? _form;
    private void Close() => MudDialog.Close(DialogResult.Ok(true));

    private async Task ResetPassword()
    {
        try
        {
            _loading = true;
            if (string.IsNullOrEmpty(Model.Password))
            {
                return;
            }

            var identityResult = await GetNewMediator().Send(new ResetUserPassword.Command
            {
                UserId = Model.UserId!,
                Password = Model.Password!
            });

            if (identityResult.Succeeded)
            {
                _passwordReset = true;
            }
            else
            {
                Snackbar.Add(identityResult.ErrorMessage, Severity.Error);
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task Generate()
    {
        Model.Password = PasswordService.GeneratePassword();
        _pronunciation = PasswordService.GetPronunciation(Model.Password);

        await ResetPassword();
        _isPasswordFieldDisabled = false;
    }

    private void Cancel() => MudDialog.Cancel();
}
