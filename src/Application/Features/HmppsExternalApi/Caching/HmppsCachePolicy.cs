namespace Cfo.Cats.Application.Features.HmppsExternalApi.Caching;

/// <summary>
/// Declares how a query's HMPPS response is cached. A stored response stays valid until it is invalidated
/// (by an event) or, when <paramref name="MaxAge"/> is set, until it is older than that.
/// </summary>
/// <param name="Endpoint">Identifies the response alongside the CRN, e.g. "tier-details".</param>
/// <param name="MaxAge">Safety net so an event that never arrives cannot leave a stale response forever. Null means no limit.</param>
public sealed record HmppsCachePolicy(string Endpoint, TimeSpan? MaxAge = null);
