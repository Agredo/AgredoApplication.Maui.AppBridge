using AgredoApplication.AppBridge;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgredoApplication.Maui.AppBridge;

public static class AppBridgeExtensions
{
    /// <summary>Registers <see cref="IAppBridge"/>. An <see cref="IBridgeStore"/> that is registered before this call wins.</summary>
    /// <param name="builder">The builder of the app.</param>
    /// <param name="appId">
    /// The id under which other apps find this one, the same on every system. On Android it has to be the package name.
    /// </param>
    /// <param name="configure">The names of the shared places on Apple devices and Windows.</param>
    public static MauiAppBuilder UseAgredoAppBridge(this MauiAppBuilder builder, string appId, Action<AppBridgeOptions>? configure = null)
    {
        var options = new AppBridgeOptions();
        configure?.Invoke(options);
        builder.Services.TryAddSingleton(_ => BridgeStores.Create(appId, options));
        builder.Services.TryAddSingleton<IAppBridge>(services =>
            new AppBridgeService(appId, services.GetRequiredService<IBridgeStore>(), AppInfo.Current.Name, AppInfo.Current.VersionString));
        return builder;
    }
}
