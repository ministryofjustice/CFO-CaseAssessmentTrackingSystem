namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Components;

public partial class SelectAgeRangeDialog
{
    private int? _minimumAge;
    private int? _maximumAge;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = null!;

    [Parameter]
    public int? MinimumAge { get; set; }

    [Parameter]
    public int? MaximumAge { get; set; }

    [Parameter]
    public int MaximumAllowedAge { get; set; }

    private bool IsValid => _minimumAge is null || _maximumAge is null || _minimumAge <= _maximumAge;

    protected override void OnInitialized()
    {
        _minimumAge = MinimumAge;
        _maximumAge = MaximumAge;
    }

    private void Submit() => Dialog.Close(DialogResult.Ok(new AgeRange(_minimumAge, _maximumAge)));
}

public record AgeRange(int? Minimum, int? Maximum);
