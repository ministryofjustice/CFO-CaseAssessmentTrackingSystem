using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Application.Features.Participants.DTOs;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.Summary;

public partial class PathwayPlanSummary
{
    [CascadingParameter]
    public ParticipantSummaryDto ParticipantSummaryDto { get; set; } = null!;

    [Inject] private IMediator Mediator { get; set; } = null!;

    private IDictionary<string, string> _users = new Dictionary<string, string>();

    protected override async Task OnInitializedAsync()
    {
        var usersResult = await Mediator.Send(new GetVisibleUserSummaries.Query());
        _users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.ToDictionary(a => a.Id, e => e.DisplayName)
            : new Dictionary<string, string>();
    }

    private bool HasPathwayPlan => ParticipantSummaryDto.PathwayPlan is not null;

    private bool HasPathwayBeenReviewed => HasPathwayPlan && ParticipantSummaryDto.PathwayPlan?.LastReviewed is not null;

    private string GetDisplayName(string? userId)
        => !string.IsNullOrWhiteSpace(userId) && _users.TryGetValue(userId, out var name) ? name : "Unknown";
}
