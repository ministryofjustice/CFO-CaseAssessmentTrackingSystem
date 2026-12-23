using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Dashboard.Queries;

public static class GetEnrolmentsToProvider
{
    [RequestAuthorize(Policy = SecurityPolicies.ProviderFeedback)]
    public class Query : IQuery<Result<EnrolmentToProviderDto>>
    {
        public required DateTime StartDate { get; set; }
        public required DateTime EndDate { get; set; }
        public string? UserId { get; set; }
        public string? TenantId { get; set; }
        public bool IncludeInternalData { get; set; } = true;
        public required UserProfile CurrentUser { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork) : IQueryHandler<Query, Result<EnrolmentToProviderDto>>
    {
        public async Task<Result<EnrolmentToProviderDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            var context = unitOfWork.DbContext;
            var includeInternalData = request.IncludeInternalData && request.CurrentUser.HasInternalRole();

            var query = from pfe in context.ProviderFeedbackEnrolments
                where pfe.FeedbackType == ((int)FeedbackType.Returned)
                    && pfe.ActionDate >= request.StartDate
                    && pfe.ActionDate < request.EndDate.AddDays(1)
                    && (!string.IsNullOrWhiteSpace(request.TenantId) ? pfe.TenantId.StartsWith(request.TenantId) : true)
                join cfoUser in context.Users on pfe.CfoUserId equals cfoUser.Id into cfoUserJoin
                from cfoUser in cfoUserJoin.DefaultIfEmpty()
                join sw in context.Users on pfe.SupportWorkerId equals sw.Id into swJoin
                from sw in swJoin.DefaultIfEmpty()
                join submittedByUser in context.Users on pfe.ProviderQaUserId equals submittedByUser.Id into submittedByUserJoin
                from submittedByUser in submittedByUserJoin.DefaultIfEmpty()                
                join con in context.Contracts on pfe.ContractId equals con.Id into contractJoin
                from con in contractJoin.DefaultIfEmpty()

                select new EnrolmentsTabularData
                {
                    ContractName = con.Description,
                    ParticipantId = pfe.ParticipantId,
                    Queue = includeInternalData ? pfe.Queue : null,
                    SupportWorker = sw.DisplayName,
                    CfoUser = includeInternalData ? cfoUser.DisplayName : null,
                    PqaSubmittedDate = includeInternalData ? pfe.PqaSubmittedDate : null,
                    PqaUser = submittedByUser.DisplayName,
                    ReturnReason = pfe.ReturnReason,
                    ReturnedDate = pfe.ActionDate,
                    Message = (pfe.Message).Replace("\r", " ").Replace("\n", " ")
                };

            var result = await query.OrderBy(r => r.ReturnedDate)
                            .AsNoTracking()
                            .ToArrayAsync(cancellationToken);

            return new EnrolmentToProviderDto(result, includeInternalData);

        }

    }

    public record EnrolmentToProviderDto
    {
        public EnrolmentToProviderDto(EnrolmentsTabularData[] tabularData, bool includeInternalData = true)
        {
            TabularData = tabularData;

            var allContracts = tabularData
                .Select(td => td.ContractName)
                .Distinct()
                .OrderBy(c => c, StringComparer.CurrentCulture)
                .ToList();
            
            if (!includeInternalData)
            {
                ChartData = tabularData
                    .GroupBy(td => td.ContractName)
                    .OrderBy(g => g.Key, StringComparer.CurrentCulture)
                    .Select(g => new EnrolmentsChartData
                    {
                        ContractName = g.Key,
                        Count = g.Count()
                    })
                    .ToArray();
                return;
            }
            
            var grouped = tabularData
                .GroupBy(td => new { td.ContractName, td.Queue })
                .Select(g => new EnrolmentsChartData
                {
                    ContractName = g.Key.ContractName,
                    Queue = g.Key.Queue,
                    Count = g.Count()
                })
                .ToList();
            
            var queues = new List<string> { "Escalation", "QA2" };
            var completeData = new List<EnrolmentsChartData>();
            
            foreach (var queue in queues)
            {
                foreach (var contract in allContracts)
                {
                    var existing = grouped.FirstOrDefault(x => x.Queue == queue && x.ContractName == contract);
                    completeData.Add(existing ?? new EnrolmentsChartData
                    {
                        ContractName = contract,
                        Queue = queue,
                        Count = 0
                    });
                }
            }
            
            ChartData = completeData.ToArray();
        }
        public EnrolmentsTabularData[] TabularData { get;}
        public EnrolmentsChartData[] ChartData { get;}
    }

    public record EnrolmentsTabularData
    {
        public string? TenantId { get; set; }
        public string? ContractName { get; set; }
        public string? ParticipantId { get; set; }
        public string? Queue { get; set; }
        public string? SupportWorkerId { get; set; }
        public string? SupportWorker { get; set; }
        public string? PqaUser { get; set; }
        public string? CfoUser { get; set; }
        public DateTime? PqaSubmittedDate { get; set; }
        public string? ReturnReason { get; set; }
        public DateTime? ReturnedDate { get; set; }
        public string? Message { get; set; }
    }
    
    public record EnrolmentsChartData
    {
        public string? ContractName { get; set; }
        public string? Queue { get; set; }
        public int Count { get; set; }
    }
}
