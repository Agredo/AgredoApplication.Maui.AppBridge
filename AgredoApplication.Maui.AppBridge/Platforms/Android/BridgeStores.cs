using AgredoApplication.AppBridge;

namespace AgredoApplication.Maui.AppBridge;

internal static partial class BridgeStores
{
    public static partial IBridgeStore Create(string appId, AppBridgeOptions options) =>
        new AndroidBridgeStore(global::Android.App.Application.Context, appId);
}
