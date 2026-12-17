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
// Server calls use full addresses, so their HttpClient has no base address.
builder.Services.AddScoped(sp => new ApiClient(new HttpClient(), sp.GetRequiredService<AuthState>(), config.ApiUrl));
builder.Services.AddScoped<LocalStore>();
builder.Services.AddScoped<StaticData>();
builder.Services.AddScoped<SaveService>();
builder.Services.AddScoped<LocalizationService>();
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<Dialogs>();

var host = builder.Build();
host.Services.GetRequiredService<SaveService>().Start();
ApiClient api = host.Services.GetRequiredService<ApiClient>();
api.Failed += message => Console.WriteLine(message);
await host.RunAsync();
