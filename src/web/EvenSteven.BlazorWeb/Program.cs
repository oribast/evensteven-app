using EvenSteven.BlazorWeb.Services;
using EvenSteven.BlazorWeb.Services.Api;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace EvenSteven.BlazorWeb;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        builder.Services.AddScoped<LocalStorageService>();
        builder.Services.AddScoped<ThemeToggler>();
        builder.Services.AddScoped<ApiHttpClient>();
        builder.Services.AddScoped<RoomApiClient>();
        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

        await builder.Build().RunAsync();
    }
}
