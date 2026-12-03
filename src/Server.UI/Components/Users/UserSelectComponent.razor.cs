using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Domain.Common.Enums;

namespace Cfo.Cats.Server.UI.Components.Users;

public partial class UserSelectComponent
{
    [Parameter]
    public string TenantId { get; set; } = null!;
    [Parameter] public ApplicationUserDto? Value { get; set; }
    [Parameter] public EventCallback<ApplicationUserDto?> ValueChanged { get; set; }
    [Parameter] public string Label { get; set; } = "Select User";
    [Parameter] public string? Placeholder { get; set; } = "Choose a user...";
    [Parameter] public bool Required { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Variant Variant { get; set; } = Variant.Filled;
    [Parameter] public bool ActiveOnly { get; set; }

    [Parameter] public Func<ApplicationUserDto, bool>? Filter { get; set; }

    [Parameter] public bool ShowAllOption { get; set; }
    [Parameter] public string AllOptionLabel { get; set; } = "All Users";

    [Inject] private IMediator Mediator { get; set; } = null!;

    private ApplicationUserDto[] _users = [];

    private readonly ApplicationUserDto _allUsersOption = new();

    protected override async Task OnParametersSetAsync()
    {
        var usersResult = await Mediator.Send(new GetVisibleUsers.Query());
        var users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.AsEnumerable()
            : [];

        if (string.IsNullOrWhiteSpace(TenantId) == false)
        {
            users = users.Where(d => d.TenantId?.StartsWith(TenantId) == true);
        }
        
        if (ActiveOnly)
        {
            users = users.Where(u => u.Status == UserStatus.Active);
        }

        if(Filter is not null)
        {
            users = users.Where(Filter);
        }

        var filtered = users.OrderBy(u => u.DisplayName, StringComparer.CurrentCulture).ToArray();

        if (ShowAllOption)
        {
            _allUsersOption.Id = string.Empty;
            _allUsersOption.DisplayName = AllOptionLabel;
            _users = [_allUsersOption, .. filtered];
        }
        else
        {
            _users = filtered;
        }
    }
    
    private string GetDisplayName(ApplicationUserDto? user) => user?.DisplayName ?? string.Empty;
    private async Task HandleValueChanged(ApplicationUserDto? value)
    {
        Value = value;
        await ValueChanged.InvokeAsync(Value);
    }
}
