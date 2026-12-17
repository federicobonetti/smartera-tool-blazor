using Microsoft.JSInterop;

namespace Smartera.Web.Services;

// The browser's local storage, in place of Unity's PlayerPrefs. Keys keep Unity's names ("Language").
// When the browser refuses storage (private mode, blocked), reads give null and writes are skipped.
public class LocalStore(IJSRuntime js)
{
    public const string LanguageKey = "Language";

    public async Task<string?> GetAsync(string key)
    {
        try { return await js.InvokeAsync<string?>("localStorage.getItem", key); }
        catch (JSException) { return null; }
    }

    public async Task SetAsync(string key, string value)
    {
        try { await js.InvokeVoidAsync("localStorage.setItem", key, value); }
        catch (JSException) { }
    }
}
