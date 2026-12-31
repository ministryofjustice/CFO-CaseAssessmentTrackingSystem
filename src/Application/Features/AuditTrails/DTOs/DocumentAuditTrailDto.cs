using Cfo.Cats.Domain.Entities.Documents;

namespace Cfo.Cats.Application.Features.AuditTrails.DTOs;

public class DocumentAuditTrailDto
{
    public required Guid DocumentId { get; set; }
    public required string UserId { get; set; }
    public required string UserName { get; set; }
    public required string DocumentTitle { get; set; }
    public required string DocumentDescription { get; set; }
    public required DocumentAuditTrailRequestType RequestType { get; set; }
    public required DateTime OccurredOn { get; set; }

}
