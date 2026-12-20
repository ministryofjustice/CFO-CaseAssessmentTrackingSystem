namespace Cfo.Cats.Application.Features.Participants.Specifications;

/// <summary>
/// The minimum level of need a participant must have in a pathway (based on the RAG rating of their latest assessment).
/// </summary>
public enum PathwayNeedLevel
{
    [Description("Any")] Any,
    [Description("Amber or worse")] AmberOrWorse,
    [Description("Red")] Red
}

/// <summary>
/// Filters participants by the RAG rating of a pathway in their latest assessment.
/// </summary>
public class PathwayNeedFilter
{
    public string Pathway { get; set; } = default!;
    public PathwayNeedLevel Level { get; set; } = PathwayNeedLevel.Any;
}

/// <summary>
/// Where the answer to a question filter comes from.
/// </summary>
public enum QuestionSource
{
    [Description("Assessment")] Assessment,
    [Description("Bio")] Bio
}

/// <summary>
/// Filters participants by an answer given in their latest completed assessment or bio.
/// </summary>
public class QuestionAnswerFilter
{
    public QuestionSource? Source { get; set; }
    public string? QuestionCode { get; set; }
    /// <summary>
    /// Matches participants who gave any of these answers to the question.
    /// </summary>
    public string[] Answers { get; set; } = [];
}
