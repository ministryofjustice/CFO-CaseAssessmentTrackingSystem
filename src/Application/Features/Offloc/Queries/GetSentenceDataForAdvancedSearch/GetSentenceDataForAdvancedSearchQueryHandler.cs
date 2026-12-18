using Cfo.Cats.Application.Features.Offloc.DTOs;

namespace Cfo.Cats.Application.Features.Offloc.Queries.GetSentenceDataForAdvancedSearch;

// Auditing of this lookup (who, which NOMIS number, justification) is done by the pipeline
// because the query implements IPrivilegedAuditableRequest.
public class GetSentenceDataForAdvancedSearchQueryHandler(IOfflocService offlocService)
    : IQueryHandler<GetSentenceDataForAdvancedSearchQuery, Result<SentenceDataDto>>
{
    public async Task<Result<SentenceDataDto>> Handle(
        GetSentenceDataForAdvancedSearchQuery request,
        CancellationToken cancellationToken)
    {
        var sentenceData = await offlocService.GetSentenceDataAsync(request.NomisNumber.Trim().ToUpperInvariant());

        return sentenceData is NotFoundResult<SentenceDataDto>
            ? Result<SentenceDataDto>.Failure("No details found")
            : sentenceData;
    }
}
