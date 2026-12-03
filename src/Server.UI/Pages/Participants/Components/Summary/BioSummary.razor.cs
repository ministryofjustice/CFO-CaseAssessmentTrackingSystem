using Cfo.Cats.Application.Features.Bios.Commands;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Domain.Common.Enums;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.Summary;

public partial class BioSummary
{
    [CascadingParameter]
    public ParticipantSummaryDto ParticipantSummaryDto { get; set; } = null!;

    private IDictionary<string, string> _users = new Dictionary<string, string>();

    private string _bioIcon = String.Empty;
    private Color _bioIconColor = Color.Transparent;

    private BioSummaryDto? _bio;

    protected override void OnParametersSet() => _bio = ParticipantSummaryDto.BioSummary;

    protected override async Task OnInitializedAsync()
    {
        var usersResult = await GetNewMediator().Send(new GetVisibleUserSummaries.Query());
        _users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.ToDictionary(a => a.Id, e => e.DisplayName)
            : new Dictionary<string, string>();

        if (ParticipantSummaryDto.BioDue.HasValue)
        {
             var dueInDays = ParticipantSummaryDto.BioDueInDays!.Value!;
            switch (dueInDays)
            {
                case var _ when dueInDays <= 0:
                    _bioIcon = Icons.Material.Filled.Error;
                    _bioIconColor = Color.Error;
                     break;
                case var _ when dueInDays <= 14:
                    _bioIcon = Icons.Material.Filled.Warning;
                    _bioIconColor = Color.Warning;
                     break;
            }
        }
    }

    private string GetDisplayName(string? userId)
        => !string.IsNullOrWhiteSpace(userId) && _users.TryGetValue(userId, out var name) ? name : "Unknown";

    public async Task BeginBio()
    {
        var command = new BeginBio.Command
        {
            ParticipantId = ParticipantSummaryDto.Id
        };

        var result = await GetNewMediator().Send(command);

        if (result.Succeeded)
        {
            Navigation.NavigateTo($"/pages/workspace/participants/{ParticipantSummaryDto.Id}/bio/{result.Data}");
        }
        else
        {
            Snackbar.Add($"{result.ErrorMessage}", Severity.Error);
        }
    }

    public void ContinueBio() => Navigation.NavigateTo($"/pages/workspace/participants/{ParticipantSummaryDto.Id}/bio/{_bio!.BioId}");

    /// <summary>
    /// If true, indicates we are creating Bio. 
    /// </summary>
    private bool CanBeginBio() => _bio == null
                && ParticipantSummaryDto.IsActive;

    private bool CanRestartBio() => _bio?.BioStatus == BioStatus.Complete
               && ParticipantSummaryDto.IsActive;

    /// <summary>
    /// If true indicates we have a Bio that is continuable
    /// (i.e. Id is not null or do we need a status (Complete or Incomplete etc.))
    /// </summary>
    /// <returns></returns>
    private bool CanContinueBio() => _bio is not null
            && (_bio.BioStatus == BioStatus.InProgress || _bio.BioStatus == BioStatus.SkippedForNow)
            && ParticipantSummaryDto.IsActive;
}
