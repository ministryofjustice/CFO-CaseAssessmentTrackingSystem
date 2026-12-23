using Microsoft.JSInterop;

namespace Cfo.Cats.Server.UI.Services.JsInterop;

public class OrgChart
{
    private readonly IJSRuntime jsRuntime;

    public OrgChart(IJSRuntime jsRuntime)
    {
        this.jsRuntime = jsRuntime;
    }

    public async Task<ValueTask> Create(List<OrgItem> data)
    {
        try
        {
            var jsmodule = await jsRuntime.InvokeAsync<IJSObjectReference>("import", "/js/orgchart.js");
            await jsmodule.InvokeVoidAsync("createOrgChart", data);
            return ValueTask.CompletedTask;
        }
        catch (JSDisconnectedException)
        {
            return ValueTask.CompletedTask;
        }
    }
}
