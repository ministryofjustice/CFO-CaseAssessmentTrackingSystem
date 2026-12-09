namespace Cfo.Cats.Application.Features.HmppsExternalApi.Caching;

/// <summary>
/// A stored HMPPS External API response for a CRN and endpoint. Rows are never deleted by the cache:
/// a response that is superseded or invalidated is kept, marked as not valid. A new row is only created when the
/// content changes, so the rows for a CRN and endpoint form a history of real changes.
/// </summary>
public sealed class HmppsCachedResponse
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Crn { get; set; }
    public required string Endpoint { get; set; }
    public required string Payload { get; set; }
    public required string ContentHash { get; set; }
    public bool IsValid { get; set; } = true;
    public DateTime FetchedAtUtc { get; set; } = DateTime.UtcNow;
    /// <summary>When the API last confirmed this content; max age is measured from here.</summary>
    public DateTime LastVerifiedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? InvalidatedAtUtc { get; set; }

    public void Verify()
    {
        IsValid = true;
        InvalidatedAtUtc = null;
        LastVerifiedAtUtc = DateTime.UtcNow;
    }

    public void Invalidate()
    {
        IsValid = false;
        InvalidatedAtUtc = DateTime.UtcNow;
    }
}
