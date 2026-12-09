using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.HmppsExternalApi.Caching;
using Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;
using Cfo.Cats.Application.SecurityConstants;
using Microsoft.Extensions.Configuration;

namespace Cfo.Cats.Application.Features.HmppsExternalApi.Queries;

public static class GetTierDetails
{
    [RequestAuthorize(Policy = SecurityPolicies.AuthorizedUser)]
    public class Query : IHmppsRiskQuery<Result<TierDetailsDto>>
    {
        public required string ParticipantId { get; init; }

        public required string Crn { get; init; }

        public string Identifier() => ParticipantId;
    }

    public class Handler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IConfiguration configuration,
        IServiceProvider serviceProvider)
        : HmppsRiskQueryHandler<Query, TierDetailsDto>(unitOfWork, currentUserService, configuration, serviceProvider)
    {
        protected override HmppsCachePolicy? CachePolicy => new("tier-details", TimeSpan.FromDays(1));

        protected override Task<Result<TierDetailsDto>> FetchAsync(IHmppsExternalApiService service, string crn, CancellationToken cancellationToken)
            => service.GetTierDetailsAsync(crn, cancellationToken);
    }

    public class Validator : HmppsRiskQueryValidator<Query>;
}
