using AgredoApplication.AppBridge;
using Windows.Storage;

namespace AgredoApplication.Maui.AppBridge;

internal static partial class BridgeStores
{
    /// <summary>
    /// Windows gives all packages with the same publisher a common folder. Started without a package, for example with
    /// dotnet run, there is none. Then it is a folder of the user, so that two apps in development still find each other.
    /// </summary>
    public static partial IBridgeStore Create(string appId, AppBridgeOptions options)
    {
        if (AppInfo.Current.PackagingModel == AppPackagingModel.Unpackaged)
        {
            return new FolderBridgeStore(appId, FindUserFolder(options));
        }

        try
        {
            return new FolderBridgeStore(appId, ApplicationData.Current.GetPublisherCacheFolder(options.WindowsFolder).Path);
        }
        catch (Exception exception)
        {
            return new FolderBridgeStore(appId, null, $"""
                Package.appxmanifest does not declare the publisher folder “{options.WindowsFolder}” ({exception.Message.Trim()}). Add this inside <Package>:
                <Extensions><Extension Category="windows.publisherCacheFolders"><PublisherCacheFolders><Folder Name="{options.WindowsFolder}" /></PublisherCacheFolders></Extension></Extensions>
                """);
        }
    }
}
