using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Participants.Queries;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.ServiceDesk.Pages.Sync.Components;

public partial class SyncInformation
{
    private bool _isLoading = true;
    
    private SyncRecord[] _records = [];
    
    [CascadingParameter]
    public UserProfile UserProfile { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var result = await GetNewMediator().Send(
                new GetParticipantSyncInformation.Query
                {
                    CurrentUser = UserProfile
                },
                ComponentCancellationToken);

            if (IsDisposed == false && result is { Succeeded: true, Data: not null })
            {
                _records = result.Data.Select(x => new SyncRecord(x.Date, x.RecordCount)).ToArray();
            }
        }
        finally
        {
            _isLoading = false;
        }
        
    }

    private record SyncRecord(DateTime TheDate, int RecordCount);
}
