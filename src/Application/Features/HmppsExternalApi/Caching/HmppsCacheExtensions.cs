namespace Cfo.Cats.Application.Features.HmppsExternalApi.Caching;

public static class HmppsCacheExtensions
{
    /// <summary>
    /// Invalidates stored responses for a CRN so the next query fetches from the API.
    /// Pass an endpoint to invalidate only that response; omit it to invalidate them all. The caller saves changes.
    /// </summary>
    public static async Task InvalidateHmppsCacheAsync(
        this IApplicationDbContext context,
        string crn,
        string? endpoint = null,
        CancellationToken cancellationToken = default)
    {
        var valid = await context.HmppsCachedResponses
            .Where(c => c.Crn == crn && c.IsValid && (endpoint == null || c.Endpoint == endpoint))
            .ToListAsync(cancellationToken);

        foreach (var response in valid)
        {
            response.Invalidate();
        }
    }
}
