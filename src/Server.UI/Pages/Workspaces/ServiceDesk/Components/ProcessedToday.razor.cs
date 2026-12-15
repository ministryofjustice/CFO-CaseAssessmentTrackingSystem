using Cfo.Cats.Application.Features.QualityAssurance.DTOs;
using Cfo.Cats.Application.Features.QualityAssurance.Queries;
using Cfo.Cats.Application.SecurityConstants;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.ServiceDesk.Components;

public partial class ProcessedToday
{
    private const string RefreshSecondsConfigKey = "ServiceDeskProcessedTodayRefreshSeconds";
    private const int DefaultRefreshSeconds = 120;

    [Inject]
    public IConfiguration Configuration { get; set; } = null!;

    private PeriodicTimer? _timer;

    private bool CanViewSecondPass => HasAnyRole(RoleNames.QAManager, RoleNames.QASupportManager, RoleNames.SMT, RoleNames.SystemSupport);
    private bool CanViewEscalation => CanViewSecondPass;

    private sealed record ProcessedRow(string Type, string Queue, ProcessedCountDto Counts);

    private IEnumerable<ProcessedRow> Rows
    {
        get
        {
            yield return new("Enrolments", "First Pass", Data!.EnrolmentQa1);
            if (CanViewSecondPass)
            {
                yield return new("Enrolments", "Second Pass", Data.EnrolmentQa2);
            }
            if (CanViewEscalation)
            {
                yield return new("Enrolments", "Escalation", Data.EnrolmentEscalation);
            }
            yield return new("Activities", "First Pass", Data.ActivityQa1);
            if (CanViewSecondPass)
            {
                yield return new("Activities", "Second Pass", Data.ActivityQa2);
            }
            if (CanViewEscalation)
            {
                yield return new("Activities", "Escalation", Data.ActivityEscalation);
            }
        }
    }

    protected override IQuery<Result<ServiceDeskProcessedTodayDto>> CreateQuery() =>
        new GetServiceDeskProcessedToday.Query { CurrentUser = CurrentUser };

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        var seconds = Configuration.GetValue(RefreshSecondsConfigKey, DefaultRefreshSeconds);
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds > 0 ? seconds : DefaultRefreshSeconds));
        _ = RefreshLoopAsync(_timer);
    }

    // PeriodicTimer never overlaps ticks, so refreshes cannot run concurrently on the scoped DbContext.
    private async Task RefreshLoopAsync(PeriodicTimer timer)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(CancellationToken))
            {
                await InvokeAsync(LoadDataAsync);
            }
        }
        catch (OperationCanceledException)
        {
            // expected on dispose
        }
        catch (ObjectDisposedException)
        {
            // component disposed mid-refresh
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer?.Dispose();
        }

        base.Dispose(disposing);
    }

    private bool HasAnyRole(params string[] roles) =>
        CurrentUser.AssignedRoles.Any(userRole => roles.Contains(userRole));
}
