using Microsoft.JSInterop;

namespace Cfo.Cats.Server.UI.Services.JsInterop;

public class LocalTimezoneOffset
{
    private readonly IJSRuntime jsRuntime;

    public LocalTimezoneOffset(IJSRuntime jsRuntime)
    {
        this.jsRuntime = jsRuntime;
    }

    public async ValueTask<int> Hours()
    {
        try
        {
            var jsmodule = await jsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "/js/timezoneoffset.js"
            );
            return await jsmodule.InvokeAsync<int>(JsInteropConstants.GetTimezoneOffset);
        }
        catch (JSDisconnectedException ex)
        {
            throw new InvalidOperationException("The browser disconnected before the local timezone offset could be read.", ex);
        }
    }
}
