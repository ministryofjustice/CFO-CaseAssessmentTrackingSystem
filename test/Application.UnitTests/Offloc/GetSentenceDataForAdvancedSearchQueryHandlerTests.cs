using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Models;
using Cfo.Cats.Application.Features.Offloc.DTOs;
using Cfo.Cats.Application.Features.Offloc.Queries.GetSentenceDataForAdvancedSearch;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Offloc;

public class GetSentenceDataForAdvancedSearchQueryHandlerTests
{
    [Test]
    public async Task Handle_WhenSentenceDataReturned_ReturnsDataForNormalisedNomisNumber()
    {
        var offlocService = new Mock<IOfflocService>();
        offlocService
            .Setup(x => x.GetSentenceDataAsync("AB1234C"))
            .ReturnsAsync(Result<SentenceDataDto>.Success(new SentenceDataDto
            {
                NomsNumber = "AB1234C",
                SentenceInformation = []
            }));

        var result = await new GetSentenceDataForAdvancedSearchQueryHandler(offlocService.Object)
            .Handle(CreateQuery(" ab1234c "), CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        result.Data!.NomsNumber.ShouldBe("AB1234C");
    }

    [Test]
    public async Task Handle_WhenSentenceDataNotFound_ReturnsNoDetailsFailure()
    {
        var offlocService = new Mock<IOfflocService>();
        offlocService
            .Setup(x => x.GetSentenceDataAsync("AB1234C"))
            .ReturnsAsync(Result<SentenceDataDto>.NotFound());

        var result = await new GetSentenceDataForAdvancedSearchQueryHandler(offlocService.Object)
            .Handle(CreateQuery("AB1234C"), CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("No details found");
    }

    [Test]
    public void Query_ExposesNomisNumberAndJustificationForPipelineAuditing()
    {
        IPrivilegedAuditableRequest<Result<SentenceDataDto>> query = CreateQuery("AB1234C");

        query.Identifier().ShouldBe("AB1234C");
        query.Justification().ShouldBe("CallRef123");
    }

    [Test]
    public void Validator_RequiresJustification()
    {
        var query = CreateQuery("AB1234C");
        query.Justification = string.Empty;

        new GetSentenceDataForAdvancedSearchQueryValidator().Validate(query).IsValid.ShouldBeFalse();
    }

    private static GetSentenceDataForAdvancedSearchQuery CreateQuery(string nomisNumber) => new()
    {
        NomisNumber = nomisNumber,
        Justification = "CallRef123"
    };
}
