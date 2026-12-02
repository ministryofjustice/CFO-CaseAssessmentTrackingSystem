using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Activities.DTOs;
using Cfo.Cats.Application.Features.Locations.DTOs;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Entities.Activities;

namespace Cfo.Cats.Application.Features.Activities.Queries;

public static class GetActivityTemplateDetails
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IQuery<Result<ActivityQaDetailsDto>>
    {
        public required Guid ActivityId { get; init; }
        public required Guid DocumentId { get; init; }
    }

    public class Handler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        : IQueryHandler<Query, Result<ActivityQaDetailsDto>>
    {
        public async Task<Result<ActivityQaDetailsDto>> Handle(Query request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(currentUser.TenantId))
            {
                return Result<ActivityQaDetailsDto>.Failure("Unable to determine your tenant.");
            }

            var details = await ProjectDetails(ActivityTemplateAccess.VisibleTemplate(
                    unitOfWork.DbContext, request.ActivityId, request.DocumentId, currentUser.TenantId),
                    unitOfWork.DbContext, request.DocumentId)
                .SingleOrDefaultAsync(cancellationToken);

            if (details is null)
            {
                return Result<ActivityQaDetailsDto>.Failure("Activity template not found.");
            }

            return Result<ActivityQaDetailsDto>.Success(details);
        }
    }

    public static IQueryable<ActivityQaDetailsDto> ProjectDetails(
        IQueryable<Activity> activities, IApplicationDbContext db, Guid documentId) =>
        activities.Select(a => new ActivityQaDetailsDto
        {
            ActivityId = a.Id,
            TaskId = a.TaskId,
            Created = a.Created.GetValueOrDefault(),
            Status = a.Status,
            ParticipantId = a.ParticipantId,
            Definition = a.Definition,
            CommencedOn = a.CommencedOn,
            AdditionalInformation = a.AdditionalInformation,
            DocumentTitle = db.Documents.Where(d => d.Id == documentId).Select(d => d.Title).FirstOrDefault(),
            Location = new LocationDto
            {
                Id = a.TookPlaceAtLocation.Id,
                Name = a.TookPlaceAtLocation.Name,
                ContractName = a.TookPlaceAtLocation.Contract!.Description,
                GenderProvision = a.TookPlaceAtLocation.GenderProvision,
                LocationType = a.TookPlaceAtLocation.LocationType
            },
            EducationTrainingTemplate = a is EducationTrainingActivity ? new EducationTrainingDto
            {
                ParticipantId = a.ParticipantId,
                CourseTitle = ((EducationTrainingActivity)a).CourseTitle,
                CourseUrl = ((EducationTrainingActivity)a).CourseUrl,
                CourseLevel = ((EducationTrainingActivity)a).CourseLevel,
                CourseCommencedOn = ((EducationTrainingActivity)a).CourseCommencedOn,
                CourseCompletedOn = ((EducationTrainingActivity)a).CourseCompletedOn,
                CourseCompletionStatus = ((EducationTrainingActivity)a).CourseCompletionStatus
            } : null!,
            EmploymentTemplate = a is EmploymentActivity ? new EmploymentDto
            {
                ParticipantId = a.ParticipantId,
                EmploymentType = ((EmploymentActivity)a).EmploymentType,
                EmployerName = ((EmploymentActivity)a).EmployerName,
                Sector = ((EmploymentActivity)a).Sector,
                JobTitle = ((EmploymentActivity)a).JobTitle,
                Salary = ((EmploymentActivity)a).Salary,
                SalaryFrequency = ((EmploymentActivity)a).SalaryFrequency,
                EmploymentCommenced = ((EmploymentActivity)a).EmploymentCommenced
            } : null!,
            ISWTemplate = a is ISWActivity ? new IswDto
            {
                ParticipantId = a.ParticipantId,
                WraparoundSupportStartedOn = ((ISWActivity)a).WraparoundSupportStartedOn,
                BaselineAchievedOn = ((ISWActivity)a).BaselineAchievedOn,
                HoursPerformedPre = ((ISWActivity)a).HoursPerformedPre,
                HoursPerformedDuring = ((ISWActivity)a).HoursPerformedDuring,
                HoursPerformedPost = ((ISWActivity)a).HoursPerformedPost
            } : null!
        });
}
