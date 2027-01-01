using AgredoApplication.AppBridge;

namespace AgredoApplication.Maui.AppBridge;

/// <summary>The part of every system is in Platforms.</summary>
internal static partial class BridgeStores
{
    public static partial IBridgeStore Create(string appId, AppBridgeOptions options);

#if !ANDROID && !IOS && !MACCATALYST && !WINDOWS
    // Desktop apps without a package, for example on Linux. All apps of the user can open this folder.
    public static partial IBridgeStore Create(string appId, AppBridgeOptions options) => new FolderBridgeStore(appId, FindUserFolder(options));
#endif

#if !ANDROID && !IOS && !MACCATALYST
    private static string FindUserFolder(AppBridgeOptions options) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgredoApplication.AppBridge", options.WindowsFolder);
#endif
}
