using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Assessments.Queries;
using Cfo.Cats.Application.Features.PerformanceManagement.Commands;
using Cfo.Cats.Application.Features.PerformanceManagement.DTOs;
using Cfo.Cats.Application.Features.PerformanceManagement.Queries;
using Cfo.Cats.Server.UI.Pages.Participants.Components;
using Cfo.Cats.Server.UI.Pages.Workspaces.Performance.Components;
using Microsoft.JSInterop;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Performance.Pages;

public partial class DipSampleParticipantDetails
{
    [Parameter]
    public required Guid SampleId { get; set; }

    [Parameter]
    public required string ParticipantId { get; set; }

    [CascadingParameter]
    public UserProfile UserProfile { get; set; } = null!;

    [Inject]
    public IUserService UserService { get; set; } = null!;

    private string? SampleLabel => _participant is null ? null : $"{_participant.ContractName} ({_participant.PeriodFromDesc})";

    private OutcomeQualityDipSamplePathwayPlanComponent? _pathwayPlanObjectives;
    private PathwayPlanReviewHistory? _pathwayPlanReviewHistory;

    private const string HiddenText = "Hidden until consent is approved";
    private const int PathwayPlanDetailsTabIndex = 1;
    private const int PathwayPlanReviewTabIndex = 2;

    private int _activeTabIndex;

    private async Task ExpandAllPathwayPlan()
    {
        if (_pathwayPlanObjectives is not null)
        {
            await _pathwayPlanObjectives.ExpandAll();
        }

        if (_pathwayPlanReviewHistory is not null)
        {
            await _pathwayPlanReviewHistory.ExpandAll();
        }
    }

    private async Task CollapseAllPathwayPlan()
    {
        if (_pathwayPlanObjectives is not null)
        {
            await _pathwayPlanObjectives.CollapseAll();
        }

        if (_pathwayPlanReviewHistory is not null)
        {
            await _pathwayPlanReviewHistory.CollapseAll();
        }
    }

    private SubmitCsoResponse.Command? _csoCommand;

    private SubmitCsoResponse.Command SubmitCsoCommand
    {
        get =>
            _csoCommand ??= new()
            {
                CurrentUser = UserProfile,
                ParticipantId = ParticipantId,
                DipSampleId = SampleId
            };
        set => _csoCommand = value;
    }

    private SubmitCpmResponse.Command? _cpmCommand;

    private SubmitCpmResponse.Command SubmitCpmCommand
    {
        get =>
            _cpmCommand ??= new()
            {
                CurrentUser = UserProfile,
                ParticipantId = ParticipantId,
                DipSampleId = SampleId
            };
        set => _cpmCommand = value;
    }

    private SubmitFinalResponse.Command? _finalCommand;

    private SubmitFinalResponse.Command SubmitFinalCommand
    {
        get => _finalCommand ??= new()
        {
            ParticipantId = ParticipantId,
            DipSampleId = SampleId
        };
        set => _finalCommand = value;
    }

    private bool _isLoading = true;
    
    private ParticipantDipSampleDto? _participant;

    private ParticipantAssessmentDto? _latestParticipantAssessment;

    private string? _error;
    
    protected override async Task OnInitializedAsync()
    {

        try
        {
            var query = new GetOutcomeQualityDipSampleParticipant.Query()
            {
                ParticipantId = ParticipantId,
                SampleId = SampleId
            };

            var mediator = GetNewMediator();

            var dipSampleDtoResult = await mediator.Send(query, ComponentCancellationToken);

            if (IsDisposed == false)
            {
                if (dipSampleDtoResult is { Succeeded: true, Data: not null })
                {
                    _participant = dipSampleDtoResult.Data;

                    await SetLatestParticipantAssessment(mediator, ComponentCancellationToken);

                    // Saturate answers

                    SubmitCpmCommand = SubmitCpmCommand with
                    {
                        Comments = _participant.CpmComments,
                        ComplianceAnswer = _participant.CpmAnswer
                    };

                    SubmitCsoCommand = SubmitCsoCommand with
                    {
                        Comments = _participant.CsoComments,
                        ComplianceAnswer = _participant.CsoAnswer,
                        HasClearParticipantJourney = _participant.HasClearParticipantJourney,
                        ShowsTaskProgression = _participant.ShowsTaskProgression,
                        TTGDemonstratesGoodPRIProcess = _participant.TTGDemonstratesGoodPRIProcess,
                        SupportsJourney = _participant.SupportsJourney,
                        AlignsWithDoS = _participant.AlignsWithDoS,
                        TTGObjectiveTasks = _participant.TtgObjectiveTasks,
                        PreReleasePractical = _participant.PreReleasePractical
                    };

                    SubmitFinalCommand = SubmitFinalCommand with
                    {
                        Comments = _participant.FinalComments,
                        ComplianceAnswer = _participant.FinalAnswer
                    };
                }
                else
                {
                    _error = dipSampleDtoResult.ErrorMessage;
                }
            }

        }
        finally
        {
            _isLoading = false;
        }
        
    }
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            await JSRuntime.InvokeVoidAsync("removeInlineStyle", ".two-columns");
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task SetLatestParticipantAssessment(IMediator mediator, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(ParticipantId) == false)
        {
            var query = new GetAssessmentScores.Query()
            {
                ParticipantId = ParticipantId
            };

            var result = await mediator.Send(query, cancellationToken);

            if (result is { Succeeded: true, Data: not null })
            {
                _latestParticipantAssessment = result.Data.MaxBy(pa => pa.CreatedDate);
            }
        }
    }

    private async Task CsoResponseSubmitted(SubmitCsoResponse.Command command)
    {
        var mediator = GetNewMediator();
        var result = await mediator.Send(command);
        if (IsDisposed == false)
        {
            if (result is { Succeeded: true })
            {
                Snackbar.Add("Submission saved", Severity.Info);
                Navigation.NavigateTo($"/pages/workspace/performance/outcome-quality-dip-sampling/{SampleId}/");
            }
            else
            {
                Snackbar.Add($"Failed: {result.ErrorMessage}", Severity.Error);
            }
        }
    }

    private async Task CpmResponseSubmitted(SubmitCpmResponse.Command command)
    {
        var mediator = GetNewMediator();
        var result = await mediator.Send(command);
        if (IsDisposed == false)
        {
            if (result is { Succeeded: true })
            {
                Snackbar.Add("Submission saved", Severity.Info);
                Navigation.NavigateTo($"/pages/workspace/performance/outcome-quality-dip-sampling/{SampleId}/");
            }
            else
            {
                Snackbar.Add($"Failed: {result.ErrorMessage}", Severity.Error);
            }
        }
    }

    private async Task FinalResponseSubmitted(SubmitFinalResponse.Command command)
    {
        var mediator = GetNewMediator();
        var result = await mediator.Send(command);
        if(IsDisposed == false)
        {
            if (result is { Succeeded: true })
            {
                Snackbar.Add("Submission saved", Severity.Info);
                Navigation.NavigateTo($"/pages/workspace/performance/outcome-quality-dip-sampling/{SampleId}/");
            }
            else
            {
                Snackbar.Add($"Failed: {result.ErrorMessage}", Severity.Error);
            }
        }
    }
}
