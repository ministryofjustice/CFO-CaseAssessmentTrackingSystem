using Cfo.Cats.Application.Features.Payments.DTOs;
using Cfo.Cats.Application.Features.Payments.Queries;
using Cfo.Cats.Server.UI.Pages.Activities.Components;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components;

public partial class ParticipantPayments
{
    private bool _includeNonPayable;

    [Parameter, EditorRequired]
    public required string ParticipantId { get; set; }

    private ParticipantPaymentDto[] Payments => Data?.Items ?? [];

    protected override IQuery<Result<ParticipantPaymentsDto>> CreateQuery()
        => new GetParticipantPayments.Query
        {
            ParticipantId = ParticipantId,
            IncludeNonPayable = _includeNonPayable
        };

    private async Task OnIncludeNonPayableChanged(bool value)
    {
        _includeNonPayable = value;
        await LoadDataAsync();
    }

    private async Task ViewTemplate(Guid activityId, Guid documentId, string description)
    {
        var parameters = new DialogParameters<ViewActivityTemplateDialog>
        {
            { x => x.ActivityId, activityId },
            { x => x.DocumentId, documentId }
        };
        await DialogService.ShowAsync<ViewActivityTemplateDialog>(
            $"{ParticipantId}: {description}", parameters, new DialogOptions
            {
                MaxWidth = MaxWidth.ExtraLarge,
                FullWidth = true,
                CloseButton = false
            });
    }
}
