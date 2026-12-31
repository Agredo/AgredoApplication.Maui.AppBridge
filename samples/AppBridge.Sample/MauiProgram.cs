using AgredoApplication.Maui.AppBridge;

namespace AppBridge.Sample;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseAgredoAppBridge(Bridge.Me, options => options.AppleGroup = Bridge.AppleGroup);
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}
