using Microsoft.JSInterop;

namespace Smartera.Web.Services;

// MOB-1: whether the phone layout is on (narrow touch screen, see js/layout.js). Pages with a phone layout listen to
// Changed. Without JavaScript the answer stays false and the desktop layout shows.
public sealed class LayoutState(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? module;
    private DotNetObjectReference<LayoutState>? self;

    public bool IsPhone { get; private set; }
    public event Action? Changed;

    public async Task StartAsync()
    {
        if (module != null) return;
        try
        {
            module = await js.InvokeAsync<IJSObjectReference>("import", "./js/layout.js");
            self = DotNetObjectReference.Create(this);
            SetPhone(await module.InvokeAsync<bool>("watch", self));
        }
        catch (JSException) { } // the desktop layout then
    }

    [JSInvokable]
    public void SetPhone(bool phone)
    {
        if (phone == IsPhone) return;
        IsPhone = phone;
        Changed?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module != null)
            {
                await module.InvokeVoidAsync("unwatch");
                await module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException) { }
        self?.Dispose();
    }
}
