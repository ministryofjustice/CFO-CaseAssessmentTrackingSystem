namespace Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;

/// <summary>
/// A dynamic risk (risk registration) for a person, as returned by the HMPPS External API's
/// GET /v1/persons/{hmppsId}/risks/dynamic endpoint.
/// </summary>
public class DynamicRiskDto
{
    /// <summary>
    /// Registration code, e.g. "RCCO".
    /// </summary>
    public string? Code { get; init; }
    public string? Description { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? ReviewDate { get; init; }
    public string? Notes { get; init; }
}
