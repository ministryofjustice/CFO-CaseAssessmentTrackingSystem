namespace Cfo.Cats.Application.Features.AuditTrails.Specifications.DocumentAuditTrail;

public class DocumentAuditTrailAdvancedSpecification : Specification<Domain.Entities.Documents.DocumentAuditTrail>
{
    public DocumentAuditTrailAdvancedSpecification(DocumentAuditTrailAdvancedFilter filter)
    {
        var todayStart = DateExtensions.StartOfUkDayUtc();
        var tomorrowStart = DateExtensions.StartOfUkDayUtc(-1);
        var last30day = DateExtensions.StartOfUkDayUtc(30);

        Query
            .Where(q => q.RequestType == filter.RequestType, filter.RequestType is not null)
            .Where(
                p => p.UserId == filter.CurrentUser!.UserId,
                filter is { ListView: DocumentAuditTrailListView.My, CurrentUser: not null }
            )
            .Where(
                p => p.OccurredOn >= todayStart && p.OccurredOn < tomorrowStart,
                filter.ListView == DocumentAuditTrailListView.CreatedToday
            )
            .Where(p => p.OccurredOn >= last30day, filter.ListView == DocumentAuditTrailListView.Last30days)
            .Where(
                p => p.Document!.Title!.Contains(filter.Keyword!) || p.Document!.Description!.Contains(filter.Keyword!)
                || p.User!.UserName!.Contains(filter.Keyword!) || p.User!.DisplayName!.Contains(filter.Keyword!),
                filter.Keyword is not null);
    }
}
