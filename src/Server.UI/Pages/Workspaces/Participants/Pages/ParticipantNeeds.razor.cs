using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Interfaces.Locations;
using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Participants.Commands;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Application.Features.Participants.Specifications;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.ValueObjects;
using Cfo.Cats.Infrastructure.Constants;
using Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Components;
using Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Services;
using Cfo.Cats.Server.UI.Services;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Pages;

public partial class ParticipantNeeds
{
    private const int DefaultPageSize = 10;

    [Inject]
    public ILocationService LocationService { get; set; } = null!;

    [Inject]
    public IUserService UserService { get; set; } = null!;

    [Inject]
    public CatsSessionStorage SessionStorage { get; set; } = null!;

    [Inject]
    public IParticipantDialogService ParticipantDialogService { get; set; } = null!;

    private readonly string[] _pathways = AssessmentQuestionCatalogue.Pathways.ToArray();
    private Dictionary<int, string> _locations = [];
    private Dictionary<string, string> _users = [];
    private bool _summary;
    private ParticipantNeedsSummary.SummaryDto? _summaryData;
    private bool _downloading;
    private ParticipantNeedsAnswerFilters? _answerFilters;

    private ParticipantNeedsWithPagination.Query Query { get; } = new()
    {
        PageNumber = 1,
        PageSize = DefaultPageSize,
        OrderBy = "Id",
        SortDirection = "Ascending"
    };

    protected override async Task OnInitializedAsync()
    {
        _locations = LocationService.GetVisibleLocations(CurrentUser.TenantId!)
            .ToDictionary(k => k.Id, e => e.Name);

        _users = UserService.Summaries
            .Where(d => d.TenantId!.StartsWith(CurrentUser.TenantId!))
            .ToDictionary(a => a.Id, e => e.DisplayName);

        Query.Pathways = CreateDefaultPathwayFilters();

        if (CurrentUser.AssignedRoles is [])
        {
            // support workers default to MY participants; a cached query overrides this below
            Query.OwnerId = CurrentUser.UserId;
        }

        var cached = await SessionStorage.GetAsync<ParticipantNeedsSessionData>();

        if (cached is { Succeeded: true, Data: { } sd })
        {
            Query.Keyword = sd.Keyword;
            Query.Locations = sd.Locations;
            Query.OwnerId = sd.OwnerId;
            Query.Gender = sd.Gender is Sex.Male or Sex.Female ? sd.Gender : null;
            Query.MinimumAge = sd.MinimumAge;
            Query.MaximumAge = sd.MaximumAge;
            Query.OrderBy = string.IsNullOrWhiteSpace(sd.OrderBy) ? "Id" : sd.OrderBy;
            Query.SortDirection = string.IsNullOrWhiteSpace(sd.SortDirection) ? "Ascending" : sd.SortDirection;
            Query.PageNumber = sd.PageNumber < 1 ? 1 : sd.PageNumber;
            Query.Answers = sd.Answers
                .Where(a => a.Answers is { Length: > 0 }
                    && NeedsQuestionCatalogue.Find(a.Source, a.QuestionCode)?.Options is { } options
                    && a.Answers.Distinct().Count() == a.Answers.Length
                    && a.Answers.All(options.Contains))
                .Take(ParticipantNeedsWithPagination.MaximumAnswerFilters)
                .ToArray();
            _summary = sd.Summary;

            foreach (var filter in Query.Pathways)
            {
                filter.Level = sd.Pathways.FirstOrDefault(p => p.Pathway == filter.Pathway)?.Level ?? PathwayNeedLevel.Any;
            }
        }

        await Refresh();
    }

    protected override IQuery<Result<PaginatedData<ParticipantNeedsDto>>> CreateQuery()
    {
        Query.CurrentUser = CurrentUser;
        return Query;
    }

    protected override void OnError(string errorMessage)
    {
        base.OnError(errorMessage);
        Data = null;
        _summaryData = null;
    }

    private async Task Refresh()
    {
        // Render the loading state before the query starts, as building the query and
        // EF compiling it for a new combination of filters happens synchronously.
        Loading = true;
        StateHasChanged();
        await Task.Yield();

        if (_summary)
        {
            await LoadSummaryAsync();
        }
        else
        {
            await LoadDataAsync();
        }

        await SessionStorage.SetAsync(ParticipantNeedsSessionData.FromQuery(Query, _summary));
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            Loading = true;
            ErrorMessage = null;
            Query.CurrentUser = CurrentUser;

            var result = await Service.Send(new ParticipantNeedsSummary.Query { Filter = Query }, CancellationToken);

            if (result is { Succeeded: true, Data: not null })
            {
                _summaryData = result.Data;
            }
            else
            {
                _summaryData = null;
                OnError(result.ErrorMessage);
            }
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to load the participant needs summary.");
            _summaryData = null;
            ErrorMessage = "An unexpected error has occurred";
        }
        finally
        {
            Loading = false;
        }
    }

    private Task RefreshFromFirstPage()
    {
        Query.PageNumber = 1;
        return Refresh();
    }

    private static PathwayNeedFilter[] CreateDefaultPathwayFilters()
        => AssessmentQuestionCatalogue.Pathways
            .Select(p => new PathwayNeedFilter { Pathway = p, Level = PathwayNeedLevel.Any })
            .ToArray();

    private Task OnSearch(string? text)
    {
        Query.Keyword = text;
        return RefreshFromFirstPage();
    }

    private Task OnPathwayLevelChanged(PathwayNeedFilter filter, PathwayNeedLevel level)
    {
        filter.Level = level;
        return RefreshFromFirstPage();
    }

    private Task ClearNeedsFilters()
    {
        Query.Pathways = CreateDefaultPathwayFilters();
        Query.Answers = [];
        _answerFilters?.Reset();
        return RefreshFromFirstPage();
    }

    private Task OnAnswerFiltersChanged(QuestionAnswerFilter[] filters)
    {
        Query.Answers = filters;
        return RefreshFromFirstPage();
    }

    private Task OnSummaryChanged(bool summary)
    {
        _summary = summary;
        return Refresh();
    }

    private async Task ShowAssigneeDialog()
    {
        var user = await ParticipantDialogService.PromptForAssigneeAsync(
            CurrentUser,
            showAllOption: !string.IsNullOrEmpty(Query.OwnerId),
            allOptionLabel: "All Assignees");

        if (user is not null)
        {
            Query.OwnerId = string.IsNullOrEmpty(user.UserId) ? null : user.UserId;
            await RefreshFromFirstPage();
        }
    }

    private Task OnGenderChanged(string? gender)
    {
        Query.Gender = gender;
        return RefreshFromFirstPage();
    }

    private async Task ShowAgeRangeDialog()
    {
        var range = await ParticipantDialogService.PromptForAgeRangeAsync(Query.MinimumAge, Query.MaximumAge, ParticipantNeedsWithPagination.MaximumAge);

        if (range is not null)
        {
            Query.MinimumAge = range.Minimum;
            Query.MaximumAge = range.Maximum;
            await RefreshFromFirstPage();
        }
    }

    private string GetAgeRangeLabel() => (Query.MinimumAge, Query.MaximumAge) switch
    {
        ({ } min, { } max) => $"Age {min} - {max}",
        ({ } min, null) => $"Age {min}+",
        (null, { } max) => $"Age up to {max}",
        _ => "All Ages"
    };

    private async Task ShowLocationDialog()
    {
        var location = await ParticipantDialogService.PromptForLocationAsync(CurrentUser, showAllOption: Query.Locations.Length > 0);

        if (location is not null)
        {
            Query.Locations = location.Id == 0 ? [] : [location.Id];
            await RefreshFromFirstPage();
        }
    }

    private Task SortBy(string key)
    {
        if (Query.OrderBy == key)
        {
            Query.SortDirection = Query.SortDirection == nameof(SortDirection.Ascending)
                ? nameof(SortDirection.Descending)
                : nameof(SortDirection.Ascending);
        }
        else
        {
            Query.OrderBy = key;
            Query.SortDirection = nameof(SortDirection.Ascending);
        }

        return RefreshFromFirstPage();
    }

    private Task ClearSearch()
    {
        Query.Keyword = null;
        Query.Locations = [];
        Query.OwnerId = null;
        Query.Gender = null;
        Query.MinimumAge = null;
        Query.MaximumAge = null;
        Query.OrderBy = "Id";
        Query.SortDirection = nameof(SortDirection.Ascending);
        Query.Pathways = CreateDefaultPathwayFilters();
        Query.Answers = [];
        _answerFilters?.Reset();
        return RefreshFromFirstPage();
    }

    private async Task OnExport()
    {
        try
        {
            _downloading = true;
            Query.CurrentUser = CurrentUser;
            var result = await Service.Send(new ExportParticipantNeeds.Command { Query = Query, Summary = _summary }, CancellationToken);

            if (result.Succeeded)
            {
                Snackbar.Add(ConstantString.ExportSuccess, Severity.Info);
                return;
            }

            Snackbar.Add(result.ErrorMessage, Severity.Error);
        }
        catch
        {
            Snackbar.Add("An error occurred while generating your document.", Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private static Color GetToggleColour(PathwayNeedLevel level) => level switch
    {
        PathwayNeedLevel.Red => Color.Error,
        PathwayNeedLevel.AmberOrWorse => Color.Warning,
        _ => Color.Default
    };

    private static PathwayScore GetScore(ParticipantNeedsDto participant, string pathway)
        => participant.Scores.FirstOrDefault(s => s.Pathway == pathway) ?? new PathwayScore(pathway, -1);

    private void ViewParticipant(ParticipantNeedsDto item)
    {
        var targetUrl = item.EnrolmentStatus == EnrolmentStatus.IdentifiedStatus
            ? $"/pages/enrolments/{item.Id}"
            : $"/pages/workspace/participants/{item.Id}?from=needs";

        Navigation.NavigateTo(targetUrl);
    }
}
