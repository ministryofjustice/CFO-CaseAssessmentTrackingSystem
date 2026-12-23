namespace Cfo.Cats.Application.Features.AuditTrails.Specifications.SystemAuditTrail;

public class SystemAuditTrailAdvancedSpecification : Specification<AuditTrail>
{
    public SystemAuditTrailAdvancedSpecification(SystemAuditTrailAdvancedFilter filter)
    {
        var todayStart = DateExtensions.StartOfUkDayUtc();
        var tomorrowStart = DateExtensions.StartOfUkDayUtc(-1);
        var last30day = DateExtensions.StartOfUkDayUtc(30);

        Query
            .Where(p => p.PrimaryKey == filter.PrimaryKey, filter.PrimaryKey is not null)
            .Where(p => p.AuditType == filter.AuditType, filter.AuditType is not null)
            .Where(
                p => p.UserId == filter.CurrentUser!.UserId,
                filter is { ListView: SystemAuditTrailListView.My, CurrentUser: not null }
            )
            .Where(
                p => p.DateTime >= todayStart && p.DateTime < tomorrowStart,
                filter.ListView == SystemAuditTrailListView.CreatedToday
            )
            .Where(p => p.DateTime >= last30day, filter.ListView == SystemAuditTrailListView.Last30days)
            .Where(
                x => x.TableName!.Contains(filter.Keyword!) || x.Owner!.DisplayName!.Contains(filter.Keyword!),
                !string.IsNullOrEmpty(filter.Keyword)
            );
    }
}
