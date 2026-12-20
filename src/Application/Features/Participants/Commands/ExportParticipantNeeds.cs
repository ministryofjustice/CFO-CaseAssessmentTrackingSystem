using Cfo.Cats.Application.Common.Exports;
using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Interfaces.Locations;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Common.Validators;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Application.Features.Participants.Specifications;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Entities.Documents;
using Humanizer;
using Newtonsoft.Json;

namespace Cfo.Cats.Application.Features.Participants.Commands;

public static class ExportParticipantNeeds
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Command : ICommand<Result>
    {
        public required ParticipantNeedsWithPagination.Query Query { get; set; }

        /// <summary>
        /// When true, exports the answer counts of the matching participants rather than the participants themselves.
        /// </summary>
        public bool Summary { get; set; }
    }

    public class Handler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        ILocationService locationService,
        IUserService userService) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var json = JsonConvert.SerializeObject(request.Query);

            var title = request.Summary ? "Participant Needs Summary" : "Participant Needs";

            var filename = ExportDocumentNaming.BuildFileName(title);

            var ownerName = string.IsNullOrWhiteSpace(request.Query.OwnerId)
                ? null
                : userService.GetDisplayName(request.Query.OwnerId);

            var locationNames = request.Query.Locations.Length > 0
                ? string.Join(", ", request.Query.Locations
                    .Select(id => locationService.DataSource.FirstOrDefault(l => l.Id == id)?.Name ?? id.ToString()))
                : null;

            var pathways = string.Join(", ", request.Query.Pathways
                .Where(p => p.Level != PathwayNeedLevel.Any)
                .Select(p => $"{p.Pathway}: {p.Level.GetDescription()}"));

            var answers = string.Join(", ", request.Query.Answers
                .Select(a => $"{a.Source?.GetDescription()} {a.QuestionCode} = {string.Join(" or ", a.Answers)}"));

            var ages = (request.Query.MinimumAge, request.Query.MaximumAge) switch
            {
                ({ } min, { } max) => $"{min} to {max}",
                ({ } min, null) => $"{min} and over",
                (null, { } max) => $"{max} and under",
                _ => null
            };

            var description = ExportDocumentNaming.BuildDescription(
                $"{title} Export",
                ("Search", request.Query.Keyword),
                ("Locations", locationNames),
                ("Owner", ownerName),
                ("Gender", request.Query.Gender),
                ("Age", ages),
                ("Pathways", pathways),
                ("Answers", answers));

            var document = GeneratedDocument
                .Create(
                    request.Summary ? DocumentTemplate.ParticipantNeedsSummary : DocumentTemplate.ParticipantNeeds,
                    filename, description, currentUser.UserId!, currentUser.TenantId!, json);

            await unitOfWork.DbContext.Documents.AddAsync(document, cancellationToken);

            return Result.Success();
        }
    }

    public class Validator : AbstractValidator<Command>
    {
        private readonly ICurrentUserService currentUserService;
        private readonly IApplicationSettings settings;
        private readonly IUnitOfWork unitOfWork;

        public Validator(IUnitOfWork unitOfWork, ICurrentUserService currentUserService, IApplicationSettings settings)
        {
            this.currentUserService = currentUserService;
            this.settings = settings;
            this.unitOfWork = unitOfWork;

            RuleFor(c => c.Query)
                .SetValidator(new ParticipantNeedsWithPagination.Validator());

            RuleSet(ValidationConstants.RuleSet.Mediator, () =>
            {
                RuleFor(c => c)
                    .Must(WaitBeforeRequestingDocumentAgain)
                    .WithMessage($"You must wait {ExportDocumentNaming.GetDocumentExportCooldown(settings).Humanize()} between requesting documents.");
            });
        }

        private bool WaitBeforeRequestingDocumentAgain(Command c)
        {
            var cooldownPeriod = DateTime.UtcNow - ExportDocumentNaming.GetDocumentExportCooldown(settings);

            var hasRecentlyRequestedDocument = unitOfWork.DbContext.GeneratedDocuments
                .Any(d => d.CreatedBy == currentUserService.UserId && d.Created > cooldownPeriod);

            return hasRecentlyRequestedDocument is false;
        }
    }
}
