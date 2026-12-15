using Cfo.Cats.Application.Common.Exceptions;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Features.Identity.Queries.PaginationQuery;
using Cfo.Cats.Application.Features.Identity.Specifications;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Administration.Components.Users;

public partial class UserAuditDialog
{
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [Parameter, EditorRequired] public string UserName { get; set; } = null!;

    private IdentityAuditTrailsWithPagination.Query Query { get; } = new();
    private MudDataGrid<IdentityAuditTrailDto> _table = null!;
    private readonly IdentityAuditTrailDto _currentDto = new();
    private bool _loading;
    private bool _authorizationFailed;
    private int _defaultPageSize = 15;

    private async Task<GridData<IdentityAuditTrailDto>> ServerReload(GridState<IdentityAuditTrailDto> state, CancellationToken cancellationToken)
    {
        if (_authorizationFailed)
        {
            return new GridData<IdentityAuditTrailDto> { TotalItems = 0, Items = [] };
        }

        try
        {
            _loading = true;
            Query.UserName = UserName;
            Query.OrderBy = state.SortDefinitions.FirstOrDefault()?.SortBy ?? "Id";
            Query.SortDirection = state.SortDefinitions.FirstOrDefault()?.Descending ?? true
                ? nameof(SortDirection.Descending)
                : nameof(SortDirection.Ascending);
            Query.PageNumber = state.Page + 1;
            Query.PageSize = state.PageSize;

            var result = await GetNewMediator().Send(Query, cancellationToken: cancellationToken);
            if (result is { Succeeded: true, Data: not null })
            {
                return new GridData<IdentityAuditTrailDto> { TotalItems = result.Data.TotalItems, Items = result.Data.Items };    
            }
            Snackbar.Add(result.ErrorMessage, Severity.Error);
            return new GridData<IdentityAuditTrailDto>() { TotalItems = 0, Items = [] };
        }
        catch (ForbiddenException)
        {
            _authorizationFailed = true;
            Snackbar.Add("You are not authorized to view user audit history.", Severity.Error);
            MudDialog.Cancel();
            return new GridData<IdentityAuditTrailDto> { TotalItems = 0, Items = [] };
        }
        catch (UnauthorizedAccessException)
        {
            _authorizationFailed = true;
            Snackbar.Add("You are not authorized to view user audit history.", Severity.Error);
            MudDialog.Cancel();
            return new GridData<IdentityAuditTrailDto> { TotalItems = 0, Items = [] };
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task OnChangedListView(IdentityAuditTrailListView listview)
    {
        Query.ListView = listview;
        await _table.ReloadServerData();
    }

    private async Task OnRefresh() => await _table.ReloadServerData();

    private async Task OnSearch(IdentityActionType? identityActionType)
    {
        Query.IdentityActionType = identityActionType;
        await _table.ReloadServerData();
    }
}
