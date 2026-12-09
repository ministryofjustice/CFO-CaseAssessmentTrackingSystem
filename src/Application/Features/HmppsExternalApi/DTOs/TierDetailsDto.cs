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
    public TierOasysInputsDto? OasysInputs { get; init; }
}

public class TierDeliusInputsDto
{
    public TierRegistrationsDto? Registrations { get; init; }
}

public class TierRegistrationsDto
{
    public bool? HasIomNominal { get; init; }
    public bool? HasLiferIpp { get; init; }
    public bool? HasDomesticAbuse { get; init; }
    public bool? HasStalking { get; init; }
    public bool? HasChildProtection { get; init; }

    /// <summary>
    /// Complexity factor codes, e.g. "TERRORISM", "RISK_TO_CHILDREN".
    /// </summary>
    public List<string>? ComplexityFactors { get; init; }

    /// <summary>
    /// Risk of Serious Harm level, e.g. "VERY_HIGH", "HIGH", "MEDIUM", "LOW".
    /// </summary>
    public string? Rosh { get; init; }
    public string? MappaLevel { get; init; }
    public string? MappaCategory { get; init; }
    public bool? Unsupervised { get; init; }
}

public class TierOasysInputsDto
{
    public bool? EverCommittedSexualOffence { get; init; }
}
