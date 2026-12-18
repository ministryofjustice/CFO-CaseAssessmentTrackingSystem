namespace Cfo.Cats.Application.Features.Identity.Specifications;

public class IdentityAuditTrailAdvancedSpecification : Specification<IdentityAuditTrail>
{
    public IdentityAuditTrailAdvancedSpecification(IdentityAuditTrailAdvancedFilter filter)    
    {
        var todayStart = DateExtensions.StartOfUkDayUtc();
        var tomorrowStart = DateExtensions.StartOfUkDayUtc(-1);
        var last30day = DateExtensions.StartOfUkDayUtc(30);

        Query
            .Where(p => p.ActionType == filter.IdentityActionType, filter.IdentityActionType is not null)
            .Where(
                p => p.UserName!.Contains(filter.UserName!) || p.PerformedBy!.Contains(filter.UserName!),
                !string.IsNullOrWhiteSpace(filter.UserName)
            )
            .Where(
                p => p.DateTime >= todayStart && p.DateTime < tomorrowStart,
                filter.ListView == IdentityAuditTrailListView.CreatedToday
            )
            .Where(p => p.DateTime >= last30day, filter.ListView == IdentityAuditTrailListView.Last30days);

    }
}