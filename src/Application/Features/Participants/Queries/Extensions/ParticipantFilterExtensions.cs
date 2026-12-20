using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Participants.Specifications;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.Labels;

namespace Cfo.Cats.Application.Features.Participants.Queries.Extensions;

public static class ParticipantFilterExtensions
{
    public static IQueryable<Participant> ApplyKeywordSearch(
        this IQueryable<Participant> query,
        string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return query;
        }

        if (keyword.Split(" ") is { Length: 2 } segments)
        {
            return query.Where(p => p.FirstName.Contains(segments[0]) && p.LastName.Contains(segments[1]));
        }

        return query.Where(p => p.FirstName.Contains(keyword)
                             || p.LastName.Contains(keyword)
                             || p.Id.Contains(keyword)
                             || p.ExternalIdentifiers.Any(ei => ei.Value.Contains(keyword)));
    }

    public static IQueryable<Participant> ApplyLocationFilter(
        this IQueryable<Participant> query,
        int[] locations)
    {
        if (locations.Length == 0)
        {
            return query;
        }

        return query.Where(p => locations.Contains(p.CurrentLocation.Id) 
                             || (p.EnrolmentLocation != null && locations.Contains(p.EnrolmentLocation.Id)));
    }

    public static IQueryable<Participant> ApplyListViewFilter(
        this IQueryable<Participant> query,
        ParticipantListView listView) => listView switch
        {
            ParticipantListView.Default => query.Where(p =>
                p.EnrolmentStatus != EnrolmentStatus.ArchivedStatus.Value
                && p.EnrolmentStatus != EnrolmentStatus.DormantStatus.Value),
            ParticipantListView.SubmittedToAny => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.SubmittedToProviderStatus.Value ||
                p.EnrolmentStatus == EnrolmentStatus.SubmittedToAuthorityStatus.Value),
            ParticipantListView.Identified => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.IdentifiedStatus.Value),
            ParticipantListView.Enrolling => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.EnrollingStatus.Value),
            ParticipantListView.SubmittedToProvider => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.SubmittedToProviderStatus.Value),
            ParticipantListView.SubmittedToQa => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.SubmittedToAuthorityStatus.Value),
            ParticipantListView.Approved => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.ApprovedStatus.Value),
            ParticipantListView.Dormant => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.DormantStatus.Value),
            ParticipantListView.Archived => query.Where(p =>
                p.EnrolmentStatus == EnrolmentStatus.ArchivedStatus.Value),
            ParticipantListView.All => query,
            _ => throw new ArgumentOutOfRangeException(nameof(listView), listView, null)
        };

    public static IQueryable<Participant> ApplyLabelFilter(
        this IQueryable<Participant> query,
        LabelId? labelId,
        IApplicationDbContext context)
    {
        if (labelId is null)
        {
            return query;
        }

        var filteredQuery = from p in query
                           join pl in context.ParticipantLabels on p.Id equals EF.Property<string>(pl, "_participantId")
                           where EF.Property<LabelId>(pl, "LabelId") == labelId
                               && pl.Lifetime.EndDate > DateTime.UtcNow
                           select p;

        return filteredQuery.Distinct();
    }

    public static IQueryable<Participant> ApplyOwnershipFilter(
        this IQueryable<Participant> query,
        bool justMyCases,
        string? ownerId,
        string? tenantId,
        string currentUserId)
    {
        if (justMyCases)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        if (!string.IsNullOrEmpty(ownerId))
        {
            query = query.Where(p => p.OwnerId == ownerId);
        }

        if (!string.IsNullOrEmpty(tenantId))
        {
            query = query.Where(p => p.Owner!.TenantId!.StartsWith(tenantId));
        }

        return query;
    }

    public static IQueryable<Participant> ApplyGenderFilter(
        this IQueryable<Participant> query,
        string? gender)
    {
        if (string.IsNullOrEmpty(gender))
        {
            return query;
        }

        return query.Where(p => p.Gender == gender);
    }

    /// <summary>
    /// Filters by age (inclusive). The ages are converted to date of birth bounds here so the
    /// database compares dates directly rather than calculating ages.
    /// </summary>
    public static IQueryable<Participant> ApplyAgeFilter(
        this IQueryable<Participant> query,
        int? minimumAge,
        int? maximumAge)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (minimumAge.HasValue)
        {
            var latestDateOfBirth = today.LatestDateOfBirthForMinimumAge(minimumAge.Value);
            query = query.Where(p => p.DateOfBirth <= latestDateOfBirth);
        }

        if (maximumAge.HasValue)
        {
            var earliestDateOfBirth = today.EarliestDateOfBirthForMaximumAge(maximumAge.Value);
            query = query.Where(p => p.DateOfBirth >= earliestDateOfBirth);
        }

        return query;
    }

    public static IQueryable<Participant> ApplyRiskDueFilter(
        this IQueryable<Participant> query,
        DateTime? riskDue)
    {
        if (!riskDue.HasValue)
        {
            return query;
        }

        return query.Where(p => p.RiskDue <= riskDue.Value);
    }

    /// <summary>
    /// Participants whose latest completed assessment meets every pathway threshold and, for every assessment question,
    /// contains any of the selected answers.
    /// Participants without a completed assessment are excluded.
    /// </summary>
    public static IQueryable<Participant> ApplyLatestAssessmentFilter(
        this IQueryable<Participant> query,
        PathwayNeedFilter[] pathways,
        QuestionAnswerFilter[] answers,
        IApplicationDbContext context)
    {
        var matchingAssessments = context.ParticipantAssessments.AsQueryable();

        foreach (var filter in pathways.Where(f => f.Level != PathwayNeedLevel.Any))
        {
            var pathway = filter.Pathway;
            matchingAssessments = filter.Level == PathwayNeedLevel.Red
                ? matchingAssessments.Where(a => a.Scores.Any(s => s.Pathway == pathway && s.Score >= 0 && s.Score < RagThresholds.Red))
                : matchingAssessments.Where(a => a.Scores.Any(s => s.Pathway == pathway && s.Score >= 0 && s.Score <= RagThresholds.Amber));
        }

        foreach (var filter in answers.Where(f => f.Source == QuestionSource.Assessment))
        {
            var code = filter.QuestionCode;
            var options = filter.Answers;
            matchingAssessments = matchingAssessments.Where(a => a.Answers.Any(an => an.QuestionCode == code && options.Contains(an.Answer)));
        }

        return query.Where(p => context.ParticipantAssessments
            .Where(a => a.ParticipantId == p.Id && a.Completed != null)
            .OrderByDescending(a => a.Completed)
            .Select(a => a.Id)
            .Take(1)
            .Any(id => matchingAssessments.Any(a => a.Id == id)));
    }

    /// <summary>
    /// Participants whose latest completed bio, for every bio question, contains any of the selected answers.
    /// </summary>
    public static IQueryable<Participant> ApplyLatestBioFilter(
        this IQueryable<Participant> query,
        QuestionAnswerFilter[] answers,
        IApplicationDbContext context)
    {
        var bioAnswers = answers.Where(f => f.Source == QuestionSource.Bio).ToArray();

        if (bioAnswers.Length == 0)
        {
            return query;
        }

        var matchingBios = context.ParticipantBios.AsQueryable();

        foreach (var filter in bioAnswers)
        {
            var code = filter.QuestionCode;
            var options = filter.Answers;
            matchingBios = matchingBios.Where(b => b.Answers.Any(an => an.QuestionCode == code && options.Contains(an.Answer)));
        }

        return query.Where(p => context.ParticipantBios
            .Where(b => b.ParticipantId == p.Id && b.Completed != null)
            .OrderByDescending(b => b.Completed)
            .Select(b => b.Id)
            .Take(1)
            .Any(id => matchingBios.Any(b => b.Id == id)));
    }
}
