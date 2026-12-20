using Cfo.Cats.Application.Features.Participants.Queries;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Components;

public partial class ParticipantNeedsAnswerSummary
{
    [Parameter, EditorRequired]
    public ParticipantNeedsSummary.SummaryDto Summary { get; set; } = default!;
}
