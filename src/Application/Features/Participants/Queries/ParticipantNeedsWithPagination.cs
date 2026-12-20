using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries.Extensions;
using Cfo.Cats.Application.Features.Participants.Specifications;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Features.Participants.Queries;

/// <summary>
/// Searches participants by the needs identified in their latest completed assessment,
/// and optionally by answers given in their latest completed assessment and/or bio.
/// </summary>
public static class ParticipantNeedsWithPagination
{
    public const int MaximumAnswerFilters = 10;
    public const int MaximumAge = 120;

    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : PaginationFilter, IQuery<Result<PaginatedData<ParticipantNeedsDto>>>
    {
        /// <summary>
        /// The currently logged-in user
        /// </summary>
        public UserProfile? CurrentUser { get; set; }

        /// <summary>
        /// The current or enrolment location of the participant
        /// </summary>
        public int[] Locations { get; set; } = [];

        public string? OwnerId { get; set; }

        /// <summary>
        /// Either <see cref="Sex.Male"/> or <see cref="Sex.Female"/>. Null for any.
        /// </summary>
        public string? Gender { get; set; }

        /// <summary>
        /// The minimum age (inclusive) of the participant today.
        /// </summary>
        public int? MinimumAge { get; set; }

        /// <summary>
        /// The maximum age (inclusive) of the participant today.
        /// </summary>
        public int? MaximumAge { get; set; }

        /// <summary>
        /// Participants must meet every pathway threshold.
        /// </summary>
        public PathwayNeedFilter[] Pathways { get; set; } = [];

        /// <summary>
        /// For every question, participants must have given any of the selected answers (in their latest completed assessment or bio, depending on the source).
        /// </summary>
        public QuestionAnswerFilter[] Answers { get; set; } = [];
    }

    public class Handler(IUnitOfWork unitOfWork) : IQueryHandler<Query, Result<PaginatedData<ParticipantNeedsDto>>>
    {
        public async Task<Result<PaginatedData<ParticipantNeedsDto>>> Handle(Query request, CancellationToken cancellationToken)
        {
            var context = unitOfWork.DbContext;

            var query = context.Participants
                .Where(p => p.Owner!.TenantId!.StartsWith(request.CurrentUser!.TenantId!))
                .Where(p => p.EnrolmentStatus != EnrolmentStatus.ArchivedStatus.Value)
                .ApplyKeywordSearch(request.Keyword)
                .ApplyLocationFilter(request.Locations)
                .ApplyOwnershipFilter(false, request.OwnerId, null, request.CurrentUser!.UserId)
                .ApplyGenderFilter(request.Gender)
                .ApplyAgeFilter(request.MinimumAge, request.MaximumAge)
                .ApplyLatestAssessmentFilter(request.Pathways, request.Answers, context)
                .ApplyLatestBioFilter(request.Answers, context);

            var count = await query.AsNoTracking().CountAsync(cancellationToken);

            var data = await query
                .Select(p => new ParticipantNeedsDto
                {
                    Id = p.Id,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    EnrolmentStatus = p.EnrolmentStatus!,
                    CurrentLocation = p.CurrentLocation.Name,
                    EnrolmentLocation = p.EnrolmentLocation == null ? null : p.EnrolmentLocation.Name,
                    Owner = p.Owner!.DisplayName!,
                    Tenant = p.Owner!.TenantName!,
                    RiskDue = p.RiskDue,
                    AssessmentId = context.ParticipantAssessments
                        .Where(a => a.ParticipantId == p.Id && a.Completed != null)
                        .OrderByDescending(a => a.Completed)
                        .Select(a => a.Id)
                        .First(),
                    AssessmentCompleted = context.ParticipantAssessments
                        .Where(a => a.ParticipantId == p.Id && a.Completed != null)
                        .OrderByDescending(a => a.Completed)
                        .Select(a => a.Completed!.Value)
                        .First(),
                    Scores = context.ParticipantAssessments
                        .Where(a => a.ParticipantId == p.Id && a.Completed != null)
                        .OrderByDescending(a => a.Completed)
                        .Take(1)
                        .SelectMany(a => a.Scores)
                        .Select(s => new PathwayScore(s.Pathway, s.Score))
                        .ToArray()
                })
                .AsNoTracking()
                .ApplyNeedsSorting(request.OrderBy, request.SortDirection)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            return new PaginatedData<ParticipantNeedsDto>(data, count, request.PageNumber, request.PageSize);
        }
    }

    private static IQueryable<ParticipantNeedsDto> ApplyNeedsSorting(this IQueryable<ParticipantNeedsDto> query, string orderBy, string sortDirection)
    {
        var sortColumn = (orderBy ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "firstname" => nameof(ParticipantNeedsDto.FirstName),
            "lastname" => nameof(ParticipantNeedsDto.LastName),
            "enrolmentstatus" => nameof(ParticipantNeedsDto.EnrolmentStatus),
            "currentlocation" => nameof(ParticipantNeedsDto.CurrentLocation),
            "owner" => nameof(ParticipantNeedsDto.Owner),
            "tenant" => nameof(ParticipantNeedsDto.Tenant),
            "riskdue" => nameof(ParticipantNeedsDto.RiskDue),
            "assessmentcompleted" => nameof(ParticipantNeedsDto.AssessmentCompleted),
            _ => nameof(ParticipantNeedsDto.Id)
        };

        var direction = string.IsNullOrWhiteSpace(sortDirection)
                        || sortDirection.Equals("Ascending", StringComparison.OrdinalIgnoreCase)
            ? "ascending"
            : "descending";

        return query.OrderBy($"{sortColumn} {direction}");
    }

    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(r => r.Keyword)
                .Matches(ValidationConstants.Keyword)
                .WithMessage(string.Format(ValidationConstants.KeywordMessage, "Search Keyword"));

            RuleFor(r => r.PageNumber)
                .GreaterThan(0)
                .WithMessage(string.Format(ValidationConstants.PositiveNumberMessage, "Page Number"));

            RuleFor(r => r.PageSize)
                .GreaterThan(0)
                .LessThanOrEqualTo(ValidationConstants.MaximumPageSize)
                .WithMessage(ValidationConstants.MaximumPageSizeMessage);

            RuleFor(r => r.SortDirection)
                .Matches(ValidationConstants.SortDirection)
                .WithMessage(ValidationConstants.SortDirectionMessage);

            RuleFor(r => r.OrderBy)
                .Matches(ValidationConstants.AlphaNumeric)
                .WithMessage(string.Format(ValidationConstants.AlphaNumericMessage, "OrderBy"));

            RuleFor(r => r.Gender)
                .Must(g => g is null or Sex.Male or Sex.Female)
                .WithMessage($"Gender must be {Sex.Male} or {Sex.Female}");

            RuleFor(r => r.MinimumAge)
                .InclusiveBetween(0, MaximumAge)
                .WithMessage($"Minimum age must be between 0 and {MaximumAge}");

            RuleFor(r => r.MaximumAge)
                .InclusiveBetween(0, MaximumAge)
                .WithMessage($"Maximum age must be between 0 and {MaximumAge}");

            RuleFor(r => r)
                .Must(r => r.MinimumAge is null || r.MaximumAge is null || r.MinimumAge <= r.MaximumAge)
                .WithName("Age")
                .WithMessage("Minimum age cannot be greater than maximum age");

            RuleFor(r => r.Pathways)
                .NotNull()
                .Must(p => p.Select(f => f.Pathway).Distinct().Count() == p.Length)
                .WithMessage("Each pathway can only be filtered once");

            RuleForEach(r => r.Pathways)
                .Must(f => AssessmentQuestionCatalogue.Pathways.Contains(f.Pathway))
                .WithMessage("Unknown pathway")
                .Must(f => Enum.IsDefined(f.Level))
                .WithMessage("Unknown need level");

            RuleFor(r => r.Answers)
                .NotNull()
                .Must(a => a.Length <= MaximumAnswerFilters)
                .WithMessage($"A maximum of {MaximumAnswerFilters} question filters can be applied");

            RuleForEach(r => r.Answers)
                .Must(f => f.Source is { } source && Enum.IsDefined(source))
                .WithMessage("Unknown question source")
                .Must(f => NeedsQuestionCatalogue.Find(f.Source, f.QuestionCode) is not null)
                .WithMessage("Unknown question")
                .Must(f => f.Answers is { Length: > 0 })
                .WithMessage("At least one answer must be selected for each question")
                .Must(f => f.Answers is not null && f.Answers.Distinct().Count() == f.Answers.Length)
                .WithMessage("Each answer can only be selected once per question")
                .Must(f => f.Answers is not null && NeedsQuestionCatalogue.Find(f.Source, f.QuestionCode)?.Options is { } options
                    && f.Answers.All(options.Contains))
                .WithMessage("The answer is not a valid option for the question");
        }
    }
}
