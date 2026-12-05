using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Application.Common.Configuration;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Server.UI.Models;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components;

public partial class CaseSentence
{
    [Parameter]
    [EditorRequired]
    public string ParticipantId { get; set; } = null!;

    [Parameter]
    [EditorRequired]
    public bool ParticipantIsActive { get; set; }

    [CascadingParameter]
    public UserProfile CurrentUser { get; set; } = null!;

    [CascadingParameter(Name = "ParticipantDetails")]
    public ParticipantCascadingDetails? ParticipantDetails { get; set; }

    private bool _showHmppsRecords;

    private bool IsConsentGranted => ParticipantDetails?.ConsentStatus == ConsentStatus.GrantedStatus;

    protected override void OnInitialized()
        => _showHmppsRecords = Config.GetFeature(FeatureSections.HmppsSentenceInformation).IsEnabledForTenant(CurrentUser?.TenantId);
}
