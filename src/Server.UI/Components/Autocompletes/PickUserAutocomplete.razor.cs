using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Features.Identity.Queries;

namespace Cfo.Cats.Server.UI.Components.Autocompletes;

public class PickUserAutocomplete : MudAutocomplete<ApplicationUserDto>
{
    private IReadOnlyList<ApplicationUserDto> _userList = [];

    [Parameter, EditorRequired]
    public string TenantId { get; set; } = null!;

    [Inject] private IMediator Mediator { get; set; } = null!;

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        SearchFunc = SearchKeyValues;
        Clearable = true;
        ResetValueOnEmptyText = true;
        ShowProgressIndicator = true;
        Strict = true;
        MaxItems = 50;
        var usersResult = await Mediator.Send(new GetVisibleUsers.Query());
        var users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.AsEnumerable()
            : [];
        _userList = string.IsNullOrEmpty(TenantId)
            ? users.ToList().AsReadOnly()
            : users.Where(x => x.TenantId?.StartsWith(TenantId) == true).ToList().AsReadOnly();
        ToStringFunc = user => user?.DisplayName;

        await base.SetParametersAsync(parameters);
    }

    private Task<IEnumerable<ApplicationUserDto>> SearchKeyValues(string? value, CancellationToken cancellation)
    {
        var result = string.IsNullOrEmpty(value)
            ? _userList?.Select(x => x)
            : _userList
                ?.Where(x =>
                    x.UserName.Contains(value, StringComparison.OrdinalIgnoreCase)
                    || x.Email.Contains(value, StringComparison.OrdinalIgnoreCase)
                )
                .Select(x => x);

        return Task.FromResult(result?.AsEnumerable() ?? []);
    }
}
