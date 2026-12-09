namespace Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;

/// <summary>
/// Tier calculation details for a person, as returned by the HMPPS External API's
/// GET /v1/persons/{hmppsId}/tier/details endpoint.
/// </summary>
public class TierDetailsDto
{
    /// <summary>
    /// The calculated tier (e.g. "A" to "G").
    /// </summary>
    public string? TierScore { get; init; }
    public DateTime? CalculationDate { get; init; }
    public bool? Provisional { get; init; }
    public TierCalculationDto? Data { get; init; }
}

public class TierCalculationDto
{
    public string? Tier { get; init; }
    public bool? Provisional { get; init; }
    public TierDeliusInputsDto? DeliusInputs { get; init; }
}

public class TierDeliusInputsDto
{
    public TierRegistrationsDto? Registrations { get; init; }
}

public class TierRegistrationsDto
{
    public string? MappaLevel { get; init; }
    public string? MappaCategory { get; init; }
    public bool? Unsupervised { get; init; }
}
