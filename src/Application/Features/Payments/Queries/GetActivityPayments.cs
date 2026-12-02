using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Activities.Queries;
using Cfo.Cats.Application.Features.ManagementInformation;
using Cfo.Cats.Application.Features.Payments.DTOs;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Application.Features.Payments.Queries;

public static class GetActivityPayments
{
    [RequestAuthorize(Roles = $"{RoleNames.SystemSupport}, {RoleNames.Finance}")]
    public class Query : BaseFilter, IQuery<Result<ActivityPaymentsDto>>
    {
        public required int Month { get; set; }
        public required int Year { get; set; }
        public required string TenantId { get; set; }
        public string? ContractId { get; set; }
    }

    public class Handler(IUnitOfWork unitOfWork, ITargetsProvider targetsProvider, ICurrentUserService? currentUser) : IQueryHandler<Query, Result<ActivityPaymentsDto>>
    {
        public async Task<Result<ActivityPaymentsDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            ActivityPaymentsDto result = new();
            if (currentUser is not null && string.IsNullOrEmpty(currentUser.TenantId))
            {
                return Result<ActivityPaymentsDto>.Failure("Unable to determine your tenant.");
            }

            result.Items = await BuildItems(unitOfWork, request, currentUser?.TenantId).ToArrayAsync(cancellationToken);

            result.ContractSummary = result.Items
                .Where(e => e.EligibleForPayment)
                .GroupBy(e => e.Contract)
                .Select(x => new ActivityPaymentSummaryDto
                {
                    Contract = x.Key,
                    SupportWork = x.Count(g => g.Type == ActivityType.SupportWork.Name),
                    SupportWorkTarget = targetsProvider.GetTarget(x.Key, request.Month, request.Year).SupportWork,
                    CommunityAndSocial = x.Count(g => g.Type == ActivityType.CommunityAndSocial.Name),
                    CommunityAndSocialTarget = targetsProvider.GetTarget(x.Key, request.Month, request.Year).CommunityAndSocial,
                    HumanCitizenship = x.Count(g => g.Type == ActivityType.HumanCitizenship.Name),
                    HumanCitizenshipTarget = targetsProvider.GetTarget(x.Key, request.Month, request.Year).HumanCitizenship,
                    ISWSupport = x.Count(g => g.Type == ActivityType.InterventionsAndServicesWraparoundSupport.Name),
                    ISWSupportTarget = targetsProvider.GetTarget(x.Key, request.Month, request.Year).Interventions
                })
                .OrderBy(c => c.Contract)
                .ToList();

            return Result<ActivityPaymentsDto>.Success(result);
        }
    }

    public static IQueryable<ActivityPaymentDto> BuildItems(IUnitOfWork unitOfWork, Query request, string? templateTenantId)
    {
        var templates = ActivityTemplateAccess.VisibleTemplates(unitOfWork.DbContext, templateTenantId);
        var query =
        (
            from ep in unitOfWork.DbContext.ActivityPayments
            join dd in unitOfWork.DbContext.DateDimensions on ep.PaymentPeriod equals dd.TheDate
            join t in unitOfWork.DbContext.Tenants on ep.TenantId equals t.Id
            join c in unitOfWork.DbContext.Contracts on ep.ContractId equals c.Id
            join l in unitOfWork.DbContext.Locations on ep.LocationId equals l.Id
            join p in unitOfWork.DbContext.Participants on ep.ParticipantId equals p.Id
            join a in unitOfWork.DbContext.Activities on ep.ActivityId equals a.Id
            join u in unitOfWork.DbContext.Users on a.OwnerId equals u.Id into userJoin
            from u in userJoin.DefaultIfEmpty()
            where dd.TheMonth == request.Month && dd.TheYear == request.Year
            select new
            {
                ep.ActivityInput,
                ActivityId = (Guid?)ep.ActivityId,
                DocumentId = templates.Where(t => t.ActivityId == a.Id)
                    .Select(t => t.DocumentId).FirstOrDefault(),
                ep.CommencedDate,
                ep.ActivityApproved,
                PaymentDate = ep.PaymentPeriod,
                ep.ParticipantId,
                ep.EligibleForPayment,
                ep.ActivityCategory,
                ep.ActivityType,
                Contract = c.Description,
                ContractId = c.Id,
                ep.LocationType,
                Location = l.Name,
                ep.IneligibilityReason,
                ep.PaymentPeriod,
                ContractTenantId = c!.Tenant!.Id!,
                TenantName = t.Name!,
                ParticipantName = p.FirstName + " " + p.LastName,
                SupportWorkerName = u.DisplayName ?? ""
            }
        )
        .Union
        (
                from re in unitOfWork.DbContext.ReassessmentPayments
                join dd in unitOfWork.DbContext.DateDimensions on re.PaymentPeriod equals dd.TheDate
                join c in unitOfWork.DbContext.Contracts on re.ContractId equals c.Id
                join l in unitOfWork.DbContext.Locations on re.LocationId equals l.Id
                join p in unitOfWork.DbContext.Participants on re.ParticipantId equals p.Id
                join u in unitOfWork.DbContext.Users on re.SupportWorker equals u.Id into userJoin
                from u in userJoin.DefaultIfEmpty()
                where dd.TheMonth == request.Month && dd.TheYear == request.Year
                select new
                {
                    ActivityInput = re.AssessmentCreated, // AssessmentCreated
                    ActivityId = (Guid?)null,
                    DocumentId = (Guid?)null,
                    CommencedDate = re.AssessmentCompleted, // AssessmentCreated?
                    ActivityApproved = re.AssessmentCompleted,
                    PaymentDate = re.PaymentPeriod,
                    re.ParticipantId,
                    re.EligibleForPayment,
                    ActivityCategory = "Participant Reassessment",
                    ActivityType = ActivityType.SupportWork.Name,
                    Contract = c.Description,
                    ContractId = c.Id,
                    re.LocationType,
                    Location = l.Name,
                    re.IneligibilityReason,
                    re.PaymentPeriod,
                    ContractTenantId = c!.Tenant!.Id!,
                    TenantName = c.Tenant!.Name!,
                    ParticipantName = p.FirstName + " " + p.LastName,
                    SupportWorkerName = u.DisplayName ?? ""
                }
        );

        query = request.ContractId is null
            ? query.Where(q => q.ContractTenantId.StartsWith(request.TenantId))
            : query.Where(q => q.ContractId == request.ContractId);

        if (string.IsNullOrWhiteSpace(request.Keyword) is false)
        {
            query = query.Where(
                x => x.ParticipantName.Contains(request.Keyword)
                  || x.ParticipantId.Contains(request.Keyword)
                  || x.IneligibilityReason != null && x.IneligibilityReason.Contains(request.Keyword)
                  || x.ActivityCategory.Contains(request.Keyword)
                  || x.Location.Contains(request.Keyword)
                  || x.LocationType.Contains(request.Keyword)
                  || x.SupportWorkerName.Contains(request.Keyword));
        }

        // Preserve the original UNION's distinct rows; ambiguous rows cannot identify one template.
        return query.AsNoTracking()
            .GroupBy(x => new
            {
                x.ActivityInput,
                x.CommencedDate,
                x.ActivityApproved,
                x.PaymentDate,
                x.ParticipantId,
                x.EligibleForPayment,
                x.ActivityCategory,
                x.ActivityType,
                x.Contract,
                x.ContractId,
                x.LocationType,
                x.Location,
                x.IneligibilityReason,
                x.PaymentPeriod,
                x.ContractTenantId,
                x.TenantName,
                x.ParticipantName,
                x.SupportWorkerName
            })
            .Select(g => new ActivityPaymentDto
            {
                ActivityId = g.Count() == 1 ? g.Select(x => x.ActivityId).FirstOrDefault() : null,
                DocumentId = g.Count() == 1 ? g.Select(x => x.DocumentId).FirstOrDefault() : null,
                CreatedOn = g.Key.ActivityInput,
                CommencedOn = g.Key.CommencedDate,
                ActivityApproved = g.Key.ActivityApproved,
                ParticipantId = g.Key.ParticipantId,
                EligibleForPayment = g.Key.EligibleForPayment,
                Contract = g.Key.Contract,
                TenantName = g.Key.TenantName,
                Category = g.Key.ActivityCategory,
                Type = g.Key.ActivityType,
                Location = g.Key.Location,
                LocationType = g.Key.LocationType,
                IneligibilityReason = g.Key.IneligibilityReason,
                ParticipantName = g.Key.ParticipantName,
                PaymentPeriod = g.Key.PaymentPeriod,
                SupportWorkerName = g.Key.SupportWorkerName
            })
            .OrderBy(e => e.Contract)
            .ThenByDescending(e => e.CreatedOn);
    }

    public class Validator() : AbstractValidator<Query>
    {

    }

}
