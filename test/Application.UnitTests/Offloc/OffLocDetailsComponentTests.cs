using Cfo.Cats.Application.Features.Offloc.Queries.GetSentenceData;
using Cfo.Cats.Application.Features.Offloc.Queries.GetSentenceDataForAdvancedSearch;
using Cfo.Cats.Server.UI.Pages.Participants.Components.DMS.Offloc;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Offloc;

public class OffLocDetailsComponentTests
{
    [Test]
    public void CreateQuery_WithJustification_UsesAuditedSentenceLookupQuery()
    {
#pragma warning disable BL0005
        var component = new OffLocDetails { NomisNumber = "AB1234C", Justification = "CallRef123" };
#pragma warning restore BL0005

        var sentenceQuery = CreateQuery(component).ShouldBeOfType<GetSentenceDataForAdvancedSearchQuery>();
        sentenceQuery.NomisNumber.ShouldBe("AB1234C");
        sentenceQuery.Justification.ShouldBe("CallRef123");
    }

    [Test]
    public void CreateQuery_WithoutJustification_UsesStandardSentenceLookupQuery()
    {
#pragma warning disable BL0005
        var component = new OffLocDetails { NomisNumber = "AB1234C" };
#pragma warning restore BL0005

        CreateQuery(component).ShouldBeOfType<GetSentenceDataQuery>().NomisNumber.ShouldBe("AB1234C");
    }

    private static object CreateQuery(OffLocDetails component)
        => typeof(OffLocDetails)
            .GetMethod("CreateQuery", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(component, null);
}
