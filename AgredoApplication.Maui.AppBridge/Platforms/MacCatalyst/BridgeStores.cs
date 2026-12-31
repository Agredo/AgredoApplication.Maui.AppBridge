using AgredoApplication.AppBridge;
using Foundation;

namespace AgredoApplication.Maui.AppBridge;

internal static partial class BridgeStores
{
    /// <summary>The container of the app group, which only apps of the same team can open.</summary>
    public static partial IBridgeStore Create(string appId, AppBridgeOptions options)
    {
        if (options.AppleGroup is not { Length: > 0 } group)
        {
            return new FolderBridgeStore(appId, null, "Set AppBridgeOptions.AppleGroup to the id of your app group.");
        }

        var container = NSFileManager.DefaultManager.GetContainerUrl(group)?.Path;
        return new FolderBridgeStore(
            appId,
            container is null ? null : Path.Combine(container, "Library", "Application Support", "AppBridge"),
            $"This app is not in the app group “{group}”. Add it to com.apple.security.application-groups in Entitlements.plist and to the App ID in the developer account, then renew the provisioning profile.");
    }
}
