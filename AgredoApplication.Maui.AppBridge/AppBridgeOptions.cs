namespace AgredoApplication.Maui.AppBridge;

public sealed class AppBridgeOptions
{
    /// <summary>
    /// The app group on iPhone, iPad and Mac, for example “group.com.example.shared”. It has to be in the entitlements of
    /// every app. Not needed for Android and Windows.
    /// </summary>
    public string? AppleGroup { get; set; }

    /// <summary>The publisher folder on Windows. It has to be in the Package.appxmanifest of every app.</summary>
    public string WindowsFolder { get; set; } = "AppBridge";
}
