using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Locations.Queries.GetAll;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Infrastructure.Constants;
using Cfo.Cats.Server.UI.Models;
using Cfo.Cats.Server.UI.Pages.Participants.Components;
using Cfo.Cats.Server.UI.Pages.Workspaces.Performance.Components;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Pages;

public partial class Participant
{
    [Parameter] public string Id { get; set; } = null!;

    [CascadingParameter] public UserProfile UserProfile { get; set; } = null!;

    private ParticipantCascadingDetails? ParticipantCascadingDetails { get; set; }

    private bool _pathwaySummaryView;

    private CasePathwayPlan? _casePathwayPlan;
    private OutcomeQualityDipSamplePathwayPlanComponent? _summaryObjectives;
    private PathwayPlanReviewHistory? _summaryReviewHistory;
    private readonly string _rightToWorkAlertMessage = ConstantString.RightToWorkIsRequiredMessage;

    private readonly string _ownerLacksLocationVisibilityAlertMessage = ConstantString.OwnerLacksLocationVisibilityWarning;

    private readonly string _notActiveInFeedAlertMessage = ConstantString.LicenceEndedWarning;
    private bool _ownerLocationVisible = true;

    private async Task ExpandAllPathwayPlan()
    {
        if (_pathwaySummaryView)
        {
            if (_summaryObjectives is not null)
            {
                await _summaryObjectives.ExpandAll();
            }

            if (_summaryReviewHistory is not null)
            {
                await _summaryReviewHistory.ExpandAll();
            }
        }
        else if (_casePathwayPlan is not null)
        {
            await _casePathwayPlan.ExpandAll();
        }
    }

    private async Task CollapseAllPathwayPlan()
    {
        if (_pathwaySummaryView)
        {
            if (_summaryObjectives is not null)
            {
                await _summaryObjectives.CollapseAll();
            }

            if (_summaryReviewHistory is not null)
            {
                await _summaryReviewHistory.CollapseAll();
            }
        }
        else if (_casePathwayPlan is not null)
        {
            await _casePathwayPlan.CollapseAll();
        }
    }

    private bool IsConsentGranted => Data!.ConsentStatus == ConsentStatus.GrantedStatus;

    private bool ShowRightToWorkWarning() => Data!.IsRightToWorkRequired
                                  && Data!.ConsentStatus == ConsentStatus.GrantedStatus
                                  && Data.HasActiveRightToWork == false;

    private bool ShowOwnerLocationVisibilityWarning() => Data!.OwnerTenantId is not null && _ownerLocationVisible == false;

    protected override void OnDataLoaded(ParticipantSummaryDto data)
    {
        base.OnDataLoaded(data);
        ParticipantCascadingDetails = new()
        {
            Id = data.Id,
            FullName = data.ParticipantName,
            IsActive = data.IsActive,
            ConsentStatus = data.ConsentStatus,
            DateOfFirstConsent = data.DateOfFirstConsent
        };

        _ = RefreshOwnerLocationVisibility(data);
    }

    protected override IQuery<Result<ParticipantSummaryDto>> CreateQuery() => 
        new GetParticipantSummary.Query()
        {
            ParticipantId = Id,
            CurrentUser = UserProfile
        };

    private async Task RefreshOwnerLocationVisibility(ParticipantSummaryDto data)
    {
        if (string.IsNullOrEmpty(data.OwnerTenantId))
        {
            _ownerLocationVisible = true;
            return;
        }

        var result = await Service.Send(new GetAllLocationsQuery
        {
            TenantId = data.OwnerTenantId
        });

        _ownerLocationVisible = result is { Succeeded: true, Data: not null }
            && result.Data.Any(l => l.Name.Equals(data.Location, StringComparison.CurrentCultureIgnoreCase));

        if (IsDisposed == false)
        {
            await InvokeAsync(StateHasChanged);
        }
    }
}