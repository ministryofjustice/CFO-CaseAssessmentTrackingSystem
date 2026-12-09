using Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;
using Cfo.Cats.Application.Features.HmppsExternalApi.Queries;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.HmppsRisk;

public partial class DynamicRiskDetail : CatsComponent<DynamicRiskDto[]>
{
    [Parameter]
    [EditorRequired]
    public string ParticipantId { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public string Crn { get; set; } = default!;

    protected override IQuery<Result<DynamicRiskDto[]>> CreateQuery() => new GetDynamicRisks.Query
    {
        ParticipantId = ParticipantId,
        Crn = Crn
    };

    private Task ShowNotes(DynamicRiskDto risk) => DialogService.ShowAsync<RiskNotesDialog>(
        "Notes",
        new DialogParameters<RiskNotesDialog>
        {
            { x => x.Title, $"Notes: {risk.Description ?? risk.Code}" },
            { x => x.Notes, risk.Notes }
        },
        new DialogOptions { MaxWidth = MaxWidth.Medium, FullWidth = true, CloseOnEscapeKey = true });
}
