using Cfo.Cats.Application.Features.Assessments.DTOs;
using Cfo.Cats.Domain.ValueObjects;
using Color = MudBlazor.Color;

namespace Cfo.Cats.Server.UI.Pages.Participants.Components;

public partial class RagComponent
{
    [Parameter, EditorRequired]
    public PathwayScore Pathway { get; set; } = default!;

    [Parameter]
    public RenderFragment? TooltipContent { get; set; }

    internal static (string Background, string Foreground) GetColor(double ragScore) =>
        ragScore switch
        {
            > RagThresholds.Amber => ("#00703C", "white"), // GOV.UK green
            >= RagThresholds.Red => ("#FFBF00", "black"), // amber
            < 0 => ("#B1B4B6", "black"), // GOV.UK grey
            _ => ("#D52307", "white"), // GOV.UK red
        };
}