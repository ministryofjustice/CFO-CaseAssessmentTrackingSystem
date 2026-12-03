using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Features.Identity.Queries;

namespace Cfo.Cats.Server.UI.Components.Autocompletes;

public class PickSuperiorIdAutocomplete : MudAutocomplete<string>
{
    private List<ApplicationUserDto>? _userList;
    [Parameter] public string? TenantId { get; set; }
    [Parameter] public string? OwnerName { get; set; }

    [Inject] private IMediator Mediator { get; set; } = null!;
    public PickSuperiorIdAutocomplete()
    {
        SearchFunc = SearchKeyValues;
        ToStringFunc = ConvertIdToUserName;
        Clearable = true;
        Dense = true;
        ResetValueOnEmptyText = true;
        ShowProgressIndicator = true;
        MaxItems = 200;
    }

    protected override async Task OnParametersSetAsync() => await LoadUserDataAsync();

    private Task LoadUserDataAsync() => LoadUserDataCoreAsync();

    private async Task LoadUserDataCoreAsync()
    {
        var usersResult = await Mediator.Send(new GetVisibleUsers.Query());
        var users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data
            : [];
        _userList = users
            .Where(x => TenantId == null || x.TenantId == TenantId)
            .ToList();
    }

    private Task<IEnumerable<string>> SearchKeyValues(string? value, CancellationToken cancellation)
    {
        if (_userList == null)
        {
            return Task.FromResult<IEnumerable<string>>(new List<string>());
        }

        var query = _userList.AsQueryable();

        if (!string.IsNullOrWhiteSpace(value))
        {
            query = query.Where(x => x.UserName.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                                     x.Email.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(OwnerName))
        {
            query = query.Where(x => !x.UserName.Equals(OwnerName, StringComparison.OrdinalIgnoreCase));
        }

        var result = query.Select(x => x.Id).Take(MaxItems ?? 50).ToList();

        return Task.FromResult(result.AsEnumerable());
    }

    private string ConvertIdToUserName(string? id) => _userList?.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.UserName ?? string.Empty;
}