using System.Net;
using AdAgent.App.Services;
using Microsoft.Extensions.Logging;

namespace AdAgent.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // One HttpClient for the whole app. The cookie container keeps the ASP.NET Identity
        // login cookie, so every request after login is authenticated.
        var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true
        };
        builder.Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri(ApiConfig.BaseUrl) });

        // Scoped = one instance per BlazorWebView (effectively app-wide), and able to use NavigationManager.
        builder.Services.AddScoped<ApiClient>();
        builder.Services.AddScoped<AuthService>();
        builder.Services.AddScoped<UiService>();

        return builder.Build();
    }
}
