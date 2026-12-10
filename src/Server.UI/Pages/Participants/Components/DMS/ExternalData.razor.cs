using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Server.UI.Models;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.DMS;

public partial class ExternalData
{
    private ExternalIdentifierDto[] Identifiers { get; set; } = [];

    [Parameter] [EditorRequired] public string ParticipantId { get; set; } = null!;

    [CascadingParameter(Name = "ParticipantDetails")]
    public ParticipantCascadingDetails? ParticipantDetails { get; set; }

    private bool IsConsentGranted => ParticipantDetails?.ConsentStatus == ConsentStatus.GrantedStatus;

    protected override async Task OnInitializedAsync()
    {
        if (IsConsentGranted)
        {
            var mediator = GetNewMediator();

            var query = new GetExternalIdentifiers.Query()
            {
                ParticipantId = ParticipantId
            };

            Identifiers = await mediator.Send(query);
        }
    }
}