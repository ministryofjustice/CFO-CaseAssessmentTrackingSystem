using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Application.Features.Participants.Specifications;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Services;

public record ParticipantNeedsSessionData
{
    internal static ParticipantNeedsSessionData FromQuery(ParticipantNeedsWithPagination.Query query, bool summary)
        => new()
        {
            Locations = query.Locations,
            Keyword = query.Keyword,
            OrderBy = query.OrderBy,
            SortDirection = query.SortDirection,
            PageNumber = query.PageNumber,
            OwnerId = query.OwnerId,
            Gender = query.Gender,
            MinimumAge = query.MinimumAge,
            MaximumAge = query.MaximumAge,
            Pathways = query.Pathways,
            Answers = query.Answers,
            Summary = summary
        };

    public int[] Locations { get; init; } = [];
    public string? Keyword { get; init; }
    public string OrderBy { get; init; } = "Id";
    public string SortDirection { get; init; } = "Ascending";
    public int PageNumber { get; init; } = 1;
    public string? OwnerId { get; init; }
    public string? Gender { get; init; }
    public int? MinimumAge { get; init; }
    public int? MaximumAge { get; init; }
    public PathwayNeedFilter[] Pathways { get; init; } = [];
    public QuestionAnswerFilter[] Answers { get; init; } = [];
    public bool Summary { get; init; }
}
