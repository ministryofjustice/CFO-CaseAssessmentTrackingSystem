using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Application.Features.Participants.Specifications;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Participants;

public class ParticipantNeedsWithPaginationValidatorTests
{
    private static readonly AssessmentQuestionInfo Question = AssessmentQuestionCatalogue.Questions[0];

    private static ParticipantNeedsWithPagination.Query CreateQuery() => new()
    {
        PageNumber = 1,
        PageSize = 10,
        OrderBy = "Id",
        SortDirection = "Ascending",
        Pathways = AssessmentQuestionCatalogue.Pathways
            .Select(p => new PathwayNeedFilter { Pathway = p, Level = PathwayNeedLevel.AmberOrWorse })
            .ToArray(),
        Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = [Question.Options[0]] }]
    };

    [Test]
    public void Validator_WithValidFilters_ShouldPass()
    {
        var result = new ParticipantNeedsWithPagination.Validator().Validate(CreateQuery());

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void Validator_WithUnknownPathway_ShouldFail()
    {
        var query = CreateQuery();
        query.Pathways = [new PathwayNeedFilter { Pathway = "Not a pathway", Level = PathwayNeedLevel.Red }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithDuplicatePathway_ShouldFail()
    {
        var query = CreateQuery();
        query.Pathways = [query.Pathways[0], new PathwayNeedFilter { Pathway = query.Pathways[0].Pathway, Level = PathwayNeedLevel.Red }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithAnswerThatIsNotAnOption_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = ["Not an option"] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithUnknownQuestion_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = "ZZZ", Answers = [Question.Options[0]] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithTooManyAnswerFilters_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = Enumerable.Range(0, ParticipantNeedsWithPagination.MaximumAnswerFilters + 1)
            .Select(_ => new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = [Question.Options[0]] })
            .ToArray();

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithBioQuestion_ShouldPass()
    {
        var bioQuestion = NeedsQuestionCatalogue.Questions.First(q => q.Source == QuestionSource.Bio);
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Bio, QuestionCode = bioQuestion.Code, Answers = [bioQuestion.Options[0]] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void Validator_WithAnswerOnlyValidForTheOtherSource_ShouldFail()
    {
        // Assessment and bio question codes overlap (e.g. A1), so answers must be checked against the right source.
        var (assessment, bio) = NeedsQuestionCatalogue.Questions
            .Where(q => q.Source == QuestionSource.Assessment)
            .Join(NeedsQuestionCatalogue.Questions.Where(q => q.Source == QuestionSource.Bio), a => a.Code, b => b.Code, (a, b) => (a, b))
            .First(pair => pair.a.Options.Except(pair.b.Options).Any());
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Bio, QuestionCode = bio.Code, Answers = [assessment.Options.Except(bio.Options).First()] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithoutQuestionSource_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { QuestionCode = Question.Code, Answers = [Question.Options[0]] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithSeveralAnswersForAQuestion_ShouldPass()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = [.. Question.Options.Take(2)] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void Validator_WithNoAnswersForAQuestion_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = [] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void Validator_WithAnyAnswerThatIsNotAnOption_ShouldFail()
    {
        var query = CreateQuery();
        query.Answers = [new QuestionAnswerFilter { Source = QuestionSource.Assessment, QuestionCode = Question.Code, Answers = [Question.Options[0], "Not an option"] }];

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [TestCase(Sex.Male)]
    [TestCase(Sex.Female)]
    [TestCase(null)]
    public void Validator_WithSupportedGender_ShouldPass(string gender)
    {
        var query = CreateQuery();
        query.Gender = gender;

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public void Validator_WithUnsupportedGender_ShouldFail()
    {
        var query = CreateQuery();
        query.Gender = Sex.Unknown;

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBeFalse();
    }

    [TestCase(18, 18, true)]
    [TestCase(18, null, true)]
    [TestCase(null, 30, true)]
    [TestCase(31, 30, false)]
    [TestCase(-1, null, false)]
    [TestCase(null, ParticipantNeedsWithPagination.MaximumAge + 1, false)]
    public void Validator_WithAgeRange_ShouldValidate(int? minimumAge, int? maximumAge, bool expected)
    {
        var query = CreateQuery();
        query.MinimumAge = minimumAge;
        query.MaximumAge = maximumAge;

        var result = new ParticipantNeedsWithPagination.Validator().Validate(query);

        result.IsValid.ShouldBe(expected);
    }
}
