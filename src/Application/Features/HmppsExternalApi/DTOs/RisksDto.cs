namespace Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;

/// <summary>
/// Risk of Serious Harm (ROSH) risks for a person, as returned by the HMPPS External API's
/// GET /v1/persons/{hmppsId}/risks/serious-harm endpoint.
/// </summary>
public class RisksDto
{
    public DateTime? AssessedOn { get; init; }
    public RiskToSelfDto? RiskToSelf { get; init; }
    public OtherRisksDto? OtherRisks { get; init; }
    public RiskSummaryDto? Summary { get; init; }
}

public class RiskToSelfDto
{
    [Description("Suicide")]
    public RiskDetailDto? Suicide { get; init; }
    [Description("Self-harm")]
    public RiskDetailDto? SelfHarm { get; init; }
    [Description("Coping in custody")]
    public RiskDetailDto? Custody { get; init; }
    [Description("Coping in a hostel")]
    public RiskDetailDto? HostelSetting { get; init; }
    [Description("Vulnerability")]
    public RiskDetailDto? Vulnerability { get; init; }
}

/// <summary>
/// Presence and history of a specific risk type. Fields are free-text/enum ("YES", "NO", "DK", "NA") as returned by the HMPPS External API.
/// </summary>
public class RiskDetailDto
{
    public string? Risk { get; init; }
    public string? Current { get; init; }
}

/// <summary>
/// Risks other than to self. Values are free-text/enum ("YES", "NO", "DK", "NA") as returned by the HMPPS External API.
/// </summary>
public class OtherRisksDto
{
    [Description("Control issues / disruptive behaviour")]
    public string? ControlIssuesDisruptiveBehaviour { get; init; }
    [Description("Breach of trust")]
    public string? BreachOfTrust { get; init; }
    [Description("Risk to other prisoners")]
    public string? RiskToOtherPrisoners { get; init; }
}

public class RiskSummaryDto
{
    public string? WhoIsAtRisk { get; init; }
    public string? NatureOfRisk { get; init; }
    public string? RiskImminence { get; init; }
    public string? RiskIncreaseFactors { get; init; }
    public string? RiskMitigationFactors { get; init; }

    /// <summary>
    /// One of "VERY_HIGH", "HIGH", "MEDIUM", "LOW".
    /// </summary>
    public string? OverallRiskLevel { get; init; }

    /// <summary>
    /// Risk level per category (e.g. "children", "public", "knownAdult", "staff", "prisoners") if the offender were released into the community.
    /// </summary>
    public Dictionary<string, string>? RiskInCommunity { get; init; }

    /// <summary>
    /// Risk level per category (e.g. "children", "public", "knownAdult", "staff", "prisoners") while in custody.
    /// </summary>
    public Dictionary<string, string>? RiskInCustody { get; init; }
}
