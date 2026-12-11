using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Dashboard.Queries;

public static class GetActivitiesToProvider
{
    [RequestAuthorize(Policy = SecurityPolicies.ProviderFeedback)]
    public class Query : IQuery<Result<ActivitiesToProviderDto>>
    {
        public required DateTime StartDate { get; set; }
        public required DateTime EndDate { get; set; }
        public string? UserId { get; set; }
        public string? TenantId { get; set; }
        public bool IncludeInternalData { get; set; } = true;
        public required UserProfile CurrentUser { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork) : IQueryHandler<Query, Result<ActivitiesToProviderDto>>
    {
        
        public async Task<Result<ActivitiesToProviderDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var context = unitOfWork.DbContext;
            var includeInternalData = request.IncludeInternalData && request.CurrentUser.HasInternalRole();

            var query = from pfa in context.ProviderFeedbackActivities.AsNoTracking()
                where pfa.FeedbackType == ((int)FeedbackType.Returned)
                    && pfa.ActionDate >= request.StartDate
                    && pfa.ActionDate < request.EndDate.AddDays(1)
                    && (!string.IsNullOrWhiteSpace(request.TenantId) ? pfa.TenantId.StartsWith(request.TenantId) : true)
                join cfoUser in context.Users on pfa.CfoUserId equals cfoUser.Id into cfoUserJoin
                from cfoUser in cfoUserJoin.DefaultIfEmpty()
                join sw in context.Users on pfa.SupportWorkerId equals sw.Id into swJoin
                from sw in swJoin.DefaultIfEmpty()
                join a in context.Activities on pfa.ActivityId equals a.Id.ToString() into activityJoin
                from a in activityJoin.DefaultIfEmpty()
                join submittedByUser in context.Users on pfa.ProviderQaUserId equals submittedByUser.Id into submittedByUserJoin
                from submittedByUser in submittedByUserJoin.DefaultIfEmpty()
                join con in context.Contracts on pfa.ContractId equals con.Id into contractJoin
                from con in contractJoin.DefaultIfEmpty()

                select new ActivitiesTabularData
                {
                    ContractName = con.Description,
                    ParticipantId = pfa.ParticipantId,
                    Queue = includeInternalData ? pfa.Queue : null,
                    ActivityType = a.Type,
                    SupportWorker = sw.DisplayName,
                    CfoUser = includeInternalData ? cfoUser.DisplayName : null,
                    PqaSubmittedDate = includeInternalData ? pfa.PqaSubmittedDate : null,
                    PqaUser = submittedByUser.DisplayName,
                    ReturnReason = pfa.ReturnReason,
                    ReturnedDate = pfa.ActionDate,
                    Message = pfa.Message
                };

            var result = await query.OrderBy(r => r.ReturnedDate)
                            .AsNoTracking()
                            .ToArrayAsync(cancellationToken);

            return new ActivitiesToProviderDto(result, includeInternalData);
        }
    }

    public record ActivitiesToProviderDto
    {
        public ActivitiesToProviderDto(ActivitiesTabularData[] tabularData, bool includeInternalData = true)
        {
            TabularData = tabularData;
            
            // Get all unique contracts first, sorted
            var allContracts = tabularData
                .Select(td => td.ContractName)
                .Distinct()
                .OrderBy(c => c, StringComparer.CurrentCulture)
                .ToList();
            
            // Get all unique activity types
            var allActivityTypes = tabularData
                .Select(td => td.ActivityType)
                .Where(at => at != null)
                .Distinct()
                .OrderBy(at => at!.Name, StringComparer.CurrentCulture)
                .ToList();
            
            // Group the actual data
            var grouped = tabularData
                .GroupBy(td => new { td.ContractName, td.ActivityType })
                .Select(g => new ActivitiesChartData
                {
                    ContractName = g.Key.ContractName,
                    ActivityType = g.Key.ActivityType,
                    Count = g.Count(),
                    EscalationQueue = g.Count(x => x.Queue == "Escalation"),
                    QA2Queue = g.Count(x => x.Queue == "QA2")
                })
                .ToList();
            
            // Ensure each ActivityType has entries for all contracts (with 0 if missing)
            var completeData = new List<ActivitiesChartData>();
            
            foreach (var activityType in allActivityTypes)
            {
                foreach (var contract in allContracts)
                {
                    var existing = grouped.FirstOrDefault(x => 
                        x.ActivityType == activityType && 
                        x.ContractName == contract);
                        
                    completeData.Add(existing ?? new ActivitiesChartData
                    {
                        ContractName = contract,
                        ActivityType = activityType,
                        Count = 0,
                        EscalationQueue = 0,
                        QA2Queue = 0
                    });
                }
            }

            if (!includeInternalData)
            {
                completeData = completeData
                    .GroupBy(td => new { td.ContractName, td.ActivityType })
                    .Select(g => new ActivitiesChartData
                    {
                        ContractName = g.Key.ContractName,
                        ActivityType = g.Key.ActivityType,
                        Count = g.Sum(x => x.Count)
                    })
                    .ToList();
            }
            
            ChartData = completeData.ToArray();
        }
        public ActivitiesTabularData[] TabularData { get;}
        public ActivitiesChartData[] ChartData { get;}
    }

    public record ActivitiesTabularData
    {
        public string? TenantId { get; set; }
        public string? ContractName { get; set; }
        public ActivityType? ActivityType { get; set; }
        public string? Queue { get; set; }
        public string? ActivityId { get; set; } 
        public string? ParticipantId { get; set; }
        public string? SupportWorkerId { get; set; }
        public string? SupportWorker { get; set; }
        public string? PqaUser { get; set; }
        public string? CfoUser { get; set; }
        public DateTime? PqaSubmittedDate { get; set; }
        public string? ReturnReason { get; set; }
        public DateTime? ReturnedDate { get; set; }
        public string? Message { get; set; }
    }
    
    public record ActivitiesChartData
    {
        public string? ContractName { get; set; }
        public ActivityType? ActivityType { get; set; }
        public string? Queue { get; set; }
        public int Count { get; set; }
        public int EscalationQueue { get; set; }
        public int QA2Queue { get; set; }
    }
}
