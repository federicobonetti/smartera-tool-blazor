using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Smartera.Web;
using Smartera.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The app's own files (texts, pictures, config.json, the sample save).
var files = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
AppConfig config = await AppConfig.LoadAsync(files);

builder.Services.AddSingleton(config);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<AuthState>();
// M1-1: sign-in with AAC, standard redirect flow (authorization code + PKCE; state and nonce checked by the library).
// The return pages are authentication/login-callback and authentication/logout-callback on the app's own address.
builder.Services.AddOidcAuthentication(options =>
{
    options.ProviderOptions.Authority = config.Authority;
    options.ProviderOptions.ClientId = config.ClientId;
    options.ProviderOptions.ResponseType = "code";
    options.ProviderOptions.DefaultScopes.Clear();
    foreach (string scope in config.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        options.ProviderOptions.DefaultScopes.Add(scope);
});
// Server calls use full addresses, so their HttpClient has no base address.
builder.Services.AddScoped(sp => new ApiClient(new HttpClient(), sp.GetRequiredService<AuthState>(), config.ApiUrl));
builder.Services.AddScoped<LocalStore>();
builder.Services.AddScoped<StaticData>();
builder.Services.AddScoped<SaveService>();
builder.Services.AddScoped<LocalizationService>();
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<Dialogs>();
builder.Services.AddScoped<LayoutState>(); // MOB-1: phone or desktop layout
builder.Services.AddScoped<HintService>(); // ONB-1: first-use hints

var host = builder.Build();
host.Services.GetRequiredService<SaveService>().Start();
ApiClient api = host.Services.GetRequiredService<ApiClient>();
api.Failed += message => Console.WriteLine(message);
await host.RunAsync();
