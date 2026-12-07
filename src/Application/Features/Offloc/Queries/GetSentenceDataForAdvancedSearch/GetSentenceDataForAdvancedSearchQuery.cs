using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Offloc.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Offloc.Queries.GetSentenceDataForAdvancedSearch;

[RequestAuthorize(Policy = SecurityPolicies.ParticipantAdvancedSearch)]
public class GetSentenceDataForAdvancedSearchQuery : IPrivilegedAuditableRequest<Result<SentenceDataDto>>
{
    public string NomisNumber { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;

    string IPrivilegedAuditableRequest<Result<SentenceDataDto>>.Identifier() => NomisNumber;

    string IPrivilegedAuditableRequest<Result<SentenceDataDto>>.Justification() => Justification;
}
