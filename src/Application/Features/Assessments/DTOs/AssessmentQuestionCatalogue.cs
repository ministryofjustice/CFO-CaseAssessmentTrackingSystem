using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.Education;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.HealthAndAdditiction;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.Housing;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.Money;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.Relationships;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.ThoughtsAndBehaviours;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.WellbeingAndMentalHealth;
using Cfo.Cats.Application.Features.Assessments.DTOs.V1.Pathways.Working;

namespace Cfo.Cats.Application.Features.Assessments.DTOs;

/// <summary>
/// Describes a single question from the current assessment.
/// </summary>
public record AssessmentQuestionInfo(string Pathway, string Code, string Question, string[] Options, bool AllowsMultipleAnswers);

/// <summary>
/// A read-only catalogue of the pathways and questions that make up the current assessment.
/// </summary>
public static class AssessmentQuestionCatalogue
{
    /// <summary>
    /// Creates a new (unanswered) set of pathways, in the order they are presented to the user.
    /// </summary>
    public static PathwayBase[] CreatePathways() =>
    [
        new WorkingPathway(),
        new HousingPathway(),
        new MoneyPathway(),
        new EducationPathway(),
        new HealthAndAddictionPathway(),
        new RelationshipsPathway(),
        new ThoughtsAndBehavioursPathway(),
        new WellbeingAndMentalHealthPathway(),
    ];

    public static IReadOnlyList<string> Pathways { get; } = CreatePathways()
        .Select(p => p.Title)
        .ToArray();

    public static IReadOnlyList<AssessmentQuestionInfo> Questions { get; } = CreatePathways()
        .SelectMany(p => p.Questions().Select(q => new AssessmentQuestionInfo(
            p.Title,
            q.Code,
            q.Question,
            q.Options,
            q is MultipleChoiceQuestion)))
        .ToArray();

    public static AssessmentQuestionInfo? FindQuestion(string? code)
        => Questions.FirstOrDefault(q => q.Code == code);
}
