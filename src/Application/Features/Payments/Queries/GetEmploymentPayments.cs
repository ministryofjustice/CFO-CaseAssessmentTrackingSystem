using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.ManagementInformation;
using Cfo.Cats.Application.Features.Payments.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Payments.Queries;

public static class GetEmploymentPayments
{
    [RequestAuthorize(Roles = $"{RoleNames.SystemSupport}, {RoleNames.Finance}")]
    public class Query : BaseFilter, IQuery<Result<EmploymentPaymentsDto>>
    {
        public required int Month { get; set; }
        public required int Year { get; set; }
        public required string TenantId { get; set; }
        public string? ContractId { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork, ITargetsProvider targetsProvider, ICurrentUserService? currentUser) : IQueryHandler<Query, Result<EmploymentPaymentsDto>>
    {
        public async Task<Result<EmploymentPaymentsDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            EmploymentPaymentsDto result = new();
            if (currentUser is not null && string.IsNullOrEmpty(currentUser.TenantId))
            {
                return Result<EmploymentPaymentsDto>.Failure("Unable to determine your tenant.");
            }

            var templateTenantId = currentUser?.TenantId;
            var archivedStatus = EnrolmentStatus.ArchivedStatus;

            var query = from ep in unitOfWork.DbContext.EmploymentPayments
                        join dd in unitOfWork.DbContext.DateDimensions on ep.PaymentPeriod equals dd.TheDate
                        join c in unitOfWork.DbContext.Contracts on ep.ContractId equals c.Id
                        join l in unitOfWork.DbContext.Locations on ep.LocationId equals l.Id
                        join a in unitOfWork.DbContext.EmploymentActivities on ep.ActivityId equals a.Id
                        join u in unitOfWork.DbContext.Users on a.OwnerId equals u.Id into userJoin
                        from u in userJoin.DefaultIfEmpty()
                        where dd.TheMonth == request.Month && dd.TheYear == request.Year
                        select new
                        {
                            ep.CreatedOn,
                            ep.ActivityId,
                            DocumentId = !string.IsNullOrEmpty(templateTenantId)
                                && a.TenantId.StartsWith(templateTenantId)
                                && a.Participant != null && a.Participant.EnrolmentStatus != archivedStatus
                                && a.DocumentId != Guid.Empty ? (Guid?)a.DocumentId : null,
                            a.CommencedOn,
                            ep.ActivityApproved,
                            ep.ParticipantId,
                            ep.EligibleForPayment,
                            ep.LocationType,
                            Location = l.Name,
                            Contract = c.Description,
                            ContractId = c.Id,
                            ep.IneligibilityReason,
                            TenantId = c!.Tenant!.Id!,
                            TenantName = c.Tenant!.Name!,
                            ParticipantName = a.Participant!.FirstName + " " + a.Participant!.LastName,
                            ep.PaymentPeriod,
                            a.EmploymentType,
                            EmploymentCategory = a.Definition.Category.Name,
                            SupportWorkerName = u.DisplayName ?? ""
                        };

            query = request.ContractId is null
                ? query.Where(q => q.TenantId.StartsWith(request.TenantId))
                : query.Where(q => q.ContractId == request.ContractId);

            if (string.IsNullOrWhiteSpace(request.Keyword) is false)
            {
                query = query.Where(
                    x => x.ParticipantName.Contains(request.Keyword)
                      || x.ParticipantId.Contains(request.Keyword)
                      || x.IneligibilityReason != null && x.IneligibilityReason.Contains(request.Keyword)
                      || x.Location.Contains(request.Keyword)
                      || x.LocationType.Contains(request.Keyword)
                      || x.SupportWorkerName.Contains(request.Keyword));
            }

            result.Items = await query.AsNoTracking()
                .Select(x => new EmploymentPaymentDto
                {
                    CreatedOn = x.CreatedOn,
                    ActivityId = x.ActivityId,
                    DocumentId = x.DocumentId,
                    CommencedOn = x.CommencedOn,
                    ActivityApproved = x.ActivityApproved,
                    ParticipantId = x.ParticipantId,
                    EligibleForPayment = x.EligibleForPayment,
                    Contract = x.Contract,
                    TenantName = x.TenantName,
                    Location = x.Location,
                    LocationType = x.LocationType,
                    ParticipantName = x.ParticipantName,
                    PaymentPeriod = x.PaymentPeriod,
                    IneligibilityReason = x.IneligibilityReason,
                    EmploymentCategory = x.EmploymentCategory,
                    EmploymentType = x.EmploymentType,
                    SupportWorkerName = x.SupportWorkerName
                })
                .OrderBy(e => e.Contract)
                .ThenByDescending(e => e.CreatedOn)
                .ToArrayAsync(cancellationToken);

            result.ContractSummary = result.Items
                .Where(e => e.EligibleForPayment)
                .GroupBy(e => e.Contract)
                .Select(x => new EmploymentPaymentSummaryDto
                {
                    Contract = x.Key,
                    Employments = x.Count(),
                    EmploymentsTarget = targetsProvider.GetTarget(x.Key, request.Month, request.Year).Employment
                })
                .OrderBy(c => c.Contract)
                .ToList();

            return Result<EmploymentPaymentsDto>.Success(result);
        }
    }

    public class Validator() : AbstractValidator<Query>
    {

    }

}
