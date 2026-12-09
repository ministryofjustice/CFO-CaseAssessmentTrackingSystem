using Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;
using Cfo.Cats.Application.Features.HmppsExternalApi.Queries;
using static Cfo.Cats.Server.UI.Pages.Participants.Components.HmppsRisk.HmppsRiskDisplay;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components.HmppsRisk;

public partial class ArnsRiskDetail : CatsComponent<RisksDto>
{
    private static readonly string NotFoundMessage = new NotFoundResult<RisksDto>().ErrorMessage;

    private bool _notFound;

    [Parameter]
    [EditorRequired]
    public string ParticipantId { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public string Crn { get; set; } = default!;

    protected override IQuery<Result<RisksDto>> CreateQuery() => new GetArnsRisk.Query
    {
        ParticipantId = ParticipantId,
        Crn = Crn
    };

    protected override void OnError(string errorMessage)
    {
        base.OnError(errorMessage);
        _notFound = errorMessage == NotFoundMessage;
    }

    private IEnumerable<(string Label, string? Value)> RiskToThemselves
    {
        get
        {
            var r = Data?.RiskToSelf ?? new RiskToSelfDto();
            return
            [
                (r.GetMemberDescription(x => x.Suicide), r.Suicide?.Current),
                (r.GetMemberDescription(x => x.SelfHarm), r.SelfHarm?.Current),
                (r.GetMemberDescription(x => x.Custody), r.Custody?.Current),
                (r.GetMemberDescription(x => x.HostelSetting), r.HostelSetting?.Current),
                (r.GetMemberDescription(x => x.Vulnerability), r.Vulnerability?.Current),
            ];
        }
    }

    private static string AnswerText(string? value) => value?.ToUpperInvariant() switch
    {
        "YES" => "Yes",
        "NO" => "No",
        "DK" => "Don't know",
        null => NotRecorded,
        _ => value,
    };

    private IEnumerable<(string Label, string? Value)> OtherRiskItems
    {
        get
        {
            var o = Data?.OtherRisks ?? new OtherRisksDto();
            return
            [
                (o.GetMemberDescription(x => x.ControlIssuesDisruptiveBehaviour), o.ControlIssuesDisruptiveBehaviour),
                (o.GetMemberDescription(x => x.BreachOfTrust), o.BreachOfTrust),
                (o.GetMemberDescription(x => x.RiskToOtherPrisoners), o.RiskToOtherPrisoners),
            ];
        }
    }

    // Union of category keys across both dictionaries, so a category present in only one is still shown.
    private IEnumerable<string> RiskCategories =>
        (Data?.Summary?.RiskInCommunity?.Keys ?? Enumerable.Empty<string>())
            .Concat(Data?.Summary?.RiskInCustody?.Keys ?? Enumerable.Empty<string>())
            .Distinct()
            .Order();

    private static string? GetRiskLevel(Dictionary<string, string>? risks, string category) =>
        risks is not null && risks.TryGetValue(category, out var level) ? level : null;

    private static Color RiskLevelColor(string? level) => level switch
    {
        "VERY_HIGH" or "HIGH" => Color.Error,
        "MEDIUM" or "LOW" => Color.Warning,
        _ => Color.Default,
    };
}
