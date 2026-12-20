using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Bios.DTOs.V1.Pathways.ChildhoodExperiences;
using Cfo.Cats.Application.Features.Bios.DTOs.V1.Pathways.Diversity;
using Cfo.Cats.Application.Features.Bios.DTOs.V1.Pathways.RecentExperiences;
using Cfo.Cats.Application.Features.Participants.Specifications;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

/// <summary>
/// A question that participants can be searched by on the participant needs page.
/// </summary>
/// <param name="Source">Whether the question comes from the assessment or the bio.</param>
/// <param name="Section">The assessment pathway or bio section the question belongs to.</param>
/// <param name="SectionIcon">The icon of the assessment pathway or bio section.</param>
public record NeedsQuestionInfo(QuestionSource Source, string Section, string SectionIcon, string Code, string Question, string[] Options);

/// <summary>
/// The assessment and bio questions that participants can be searched by.
/// Question codes are only unique within a source, so lookups must include the source.
/// </summary>
public static class NeedsQuestionCatalogue
{
    public static IReadOnlyList<NeedsQuestionInfo> Questions { get; } =
    [
        .. AssessmentQuestionCatalogue.CreatePathways()
            .SelectMany(p => p.Questions()
                .Select(q => new NeedsQuestionInfo(QuestionSource.Assessment, p.Title, p.Icon, q.Code, q.Question, q.Options))),
        .. new Bios.DTOs.PathwayBase[]
            {
                new DiversityPathway(),
                new ChildhoodExperiencesPathway(),
                new RecentExperiencesPathway()
            }
            .SelectMany(p => p.Questions()
                .Select(q => new NeedsQuestionInfo(QuestionSource.Bio, p.Title, p.Icon, q.Code, q.Question, q.Options)))
    ];

    public static NeedsQuestionInfo? Find(QuestionSource? source, string? code)
        => Questions.FirstOrDefault(q => q.Source == source && q.Code == code);
}
