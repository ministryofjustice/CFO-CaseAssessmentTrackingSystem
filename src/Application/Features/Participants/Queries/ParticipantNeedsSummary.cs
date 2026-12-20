using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries.Extensions;
using Cfo.Cats.Application.Features.Participants.Specifications;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Participants.Queries;

/// <summary>
/// For the participants matching the participant needs filters, counts how many chose each option
/// of every question in their latest completed assessment and latest completed bio.
/// </summary>
public static class ParticipantNeedsSummary
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<SummaryDto>>
    {
        /// <summary>
        /// The same filters used for the paginated results. Paging and sorting are ignored.
        /// </summary>
        public required ParticipantNeedsWithPagination.Query Filter { get; set; }
    }

    /// <param name="TotalParticipants">The number of participants matching the filters (all have a completed assessment).</param>
    /// <param name="ParticipantsWithBio">How many of those participants have a completed bio.</param>
    public record SummaryDto(int TotalParticipants, int ParticipantsWithBio, QuestionSummary[] Questions);

    /// <param name="Respondents">The number of matching participants the question applies to (used for percentages).</param>
    public record QuestionSummary(QuestionSource Source, string Section, string SectionIcon, string Code, string Question, int Respondents, OptionCount[] Options);

    public record OptionCount(string Option, int Count);

    public class Handler(IUnitOfWork unitOfWork) : IQueryHandler<Query, Result<SummaryDto>>
    {
        public async Task<Result<SummaryDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var context = unitOfWork.DbContext;
            var filter = request.Filter;

            var participants = context.Participants
                .Where(p => p.Owner!.TenantId!.StartsWith(filter.CurrentUser!.TenantId!))
                .Where(p => p.EnrolmentStatus != EnrolmentStatus.ArchivedStatus.Value)
                .ApplyKeywordSearch(filter.Keyword)
                .ApplyLocationFilter(filter.Locations)
                .ApplyOwnershipFilter(false, filter.OwnerId, null, filter.CurrentUser!.UserId)
                .ApplyGenderFilter(filter.Gender)
                .ApplyAgeFilter(filter.MinimumAge, filter.MaximumAge)
                .ApplyLatestAssessmentFilter(filter.Pathways, filter.Answers, context)
                .ApplyLatestBioFilter(filter.Answers, context);

            var total = await participants.CountAsync(cancellationToken);

            var latestAssessmentIds = participants
                .Select(p => context.ParticipantAssessments
                    .Where(a => a.ParticipantId == p.Id && a.Completed != null)
                    .OrderByDescending(a => a.Completed)
                    .Select(a => a.Id)
                    .First());

            var latestBioIds = participants
                .Select(p => context.ParticipantBios
                    .Where(b => b.ParticipantId == p.Id && b.Completed != null)
                    .OrderByDescending(b => b.Completed)
                    .Select(b => (Guid?)b.Id)
                    .FirstOrDefault())
                .Where(id => id != null);

            var participantsWithBio = await latestBioIds.CountAsync(cancellationToken);

            var assessmentCounts = await context.ParticipantAssessments
                .Where(a => latestAssessmentIds.Contains(a.Id))
                .SelectMany(a => a.Answers)
                .GroupBy(an => new { an.QuestionCode, an.Answer })
                .Select(g => new { g.Key.QuestionCode, g.Key.Answer, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var bioCounts = await context.ParticipantBios
                .Where(b => latestBioIds.Contains(b.Id))
                .SelectMany(b => b.Answers)
                .GroupBy(an => new { an.QuestionCode, an.Answer })
                .Select(g => new { g.Key.QuestionCode, g.Key.Answer, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var counts = assessmentCounts
                .Select(c => (Source: QuestionSource.Assessment, c.QuestionCode, c.Answer, c.Count))
                .Concat(bioCounts.Select(c => (Source: QuestionSource.Bio, c.QuestionCode, c.Answer, c.Count)))
                .ToDictionary(c => (c.Source, c.QuestionCode, c.Answer), c => c.Count);

            var questions = NeedsQuestionCatalogue.Questions
                .Select(q => new QuestionSummary(
                    q.Source,
                    q.Section,
                    q.SectionIcon,
                    q.Code,
                    q.Question,
                    q.Source == QuestionSource.Bio ? participantsWithBio : total,
                    q.Options
                        .Select(o => new OptionCount(o, counts.GetValueOrDefault((q.Source, q.Code, o))))
                        .ToArray()))
                .ToArray();

            return Result<SummaryDto>.Success(new SummaryDto(total, participantsWithBio, questions));
        }
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(q => q.Filter)
                .NotNull()
                .SetValidator(new ParticipantNeedsWithPagination.Validator());
        }
    }
}
