using Cfo.Cats.Application.Features.Assessments.Commands;
using Cfo.Cats.Application.Features.Identity.Queries;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Humanizer;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.Summary;

public partial class AssessmentSummary
{
    [CascadingParameter]
    public ParticipantSummaryDto ParticipantSummaryDto { get; set; } = null!;

    private IDictionary<string, string> _users = new Dictionary<string, string>();

    private string _noAssessmentInfo = String.Empty;
    private string _assessmentNotCompletedInfo = String.Empty;
    private string _assessmentDueInfo = String.Empty;
    private string _assessmentDueIcon = String.Empty;
    private Color _assessmentDueIconColor = Color.Transparent;

    private AssessmentSummaryDto? _latestAssessment;

    protected override async Task OnInitializedAsync()
    {
        var usersResult = await GetNewMediator().Send(new GetVisibleUserSummaries.Query());
        _users = usersResult is { Succeeded: true, Data: not null }
            ? usersResult.Data.ToDictionary(a => a.Id, e => e.DisplayName)
            : new Dictionary<string, string>();

        _latestAssessment = ParticipantSummaryDto.Assessments is []
            ? null
            : ParticipantSummaryDto.Assessments.OrderByDescending(a => a.AssessmentDate)
                .First();

        if (_latestAssessment is null)
        {
            _noAssessmentInfo = "No assessment has been created.";
        }
        else if (_latestAssessment.Completed.HasValue)
        {
            var assessmentDueDate = DateOnly.FromDateTime(_latestAssessment.Completed.Value.AddMonths(3));

            _assessmentDueInfo = $"Due {_latestAssessment.Completed.Value.AddMonths(3).Humanize()}";

            var assessmentDueInDays = assessmentDueDate.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow.Date).DayNumber;
            switch (assessmentDueInDays)
            {
                case var _ when assessmentDueInDays <= 0:
                    _assessmentDueIcon = Icons.Material.Filled.Error;
                    _assessmentDueIconColor = Color.Error;
                    break;
                case var _ when assessmentDueInDays <= 14:
                    _assessmentDueIcon = Icons.Material.Filled.Warning;
                    _assessmentDueIconColor = Color.Warning;
                    break;
            }
        }
        else
        {
            _assessmentDueIcon = Icons.Material.Filled.Warning;
            _assessmentDueIconColor = Color.Warning;
            _assessmentNotCompletedInfo = "Assessment not completed.";
        }
    }

    private string GetDisplayName(string? userId)
        => !string.IsNullOrWhiteSpace(userId) && _users.TryGetValue(userId, out var name) ? name : "Unknown";

    public async Task BeginAssessment()
    {
        var parameters = new DialogParameters<AddAssessmentDialog>()
        {
            { x => x.Model, new BeginAssessment.Command() { ParticipantId = ParticipantSummaryDto.Id } }
        };

        var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.Small, FullWidth = true };
        var dialog = await DialogService.ShowAsync<AddAssessmentDialog>("Begin assessment for participant", parameters, options);

        var state = await dialog.Result;

        if (state is { Canceled: false })
        {
            Navigation.NavigateTo($"/pages/workspace/participants/{ParticipantSummaryDto.Id}/assessment/{state.Data}");
        }
    }

    public void ContinueAssessment()
    {
        if (CanContinueAssessment())
        {
            Navigation.NavigateTo($"/pages/workspace/participants/{ParticipantSummaryDto.Id}/assessment/{_latestAssessment!.AssessmentId}");
        }
        else
        {
            Snackbar.Add($"Unable to continue Assessment");
        }
    }

    /// <summary>
    /// If true, indicates we are creating our first ever assessment. 
    /// </summary>
    private bool CanBeginAssessment() => _latestAssessment == null
            && ParticipantSummaryDto.IsActive;

    /// <summary>
    /// If true indicates we have an assessment that is continuable
    /// (i.e. not scored)
    /// </summary>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    private bool CanContinueAssessment() => _latestAssessment is
    {
        AssessmentScored: false
    }
        && ParticipantSummaryDto.IsActive;

    /// <summary>
    /// If true indicates we have an assessment that is re creatable
    /// (i.e. we have a scored assessment and are not in QA)
    /// </summary>
    private bool CanReassess() => _latestAssessment is
    {
        AssessmentScored: true
    }
        && ParticipantSummaryDto.EnrolmentStatus.SupportsReassessment()
        && ParticipantSummaryDto.IsActive;
}
