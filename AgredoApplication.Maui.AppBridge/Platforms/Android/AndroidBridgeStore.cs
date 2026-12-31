using AgredoApplication.AppBridge;
using Android.Content;
using Android.Content.PM;

namespace AgredoApplication.Maui.AppBridge;

/// <summary>
/// Android has no folder for the apps of one developer. So every app keeps its files itself, and others ask its
/// <see cref="BridgeProvider"/> for them. Android starts the app for that if it is not running.
/// </summary>
internal sealed class AndroidBridgeStore(Context context, string appId) : IBridgeStore
{
    private readonly FolderBridgeStore files = new(appId, BridgeProvider.FolderOf(context));

    public bool IsAvailable => true;

    public Task WriteAsync(string channel, ReadOnlyMemory<byte> content) => files.WriteAsync(channel, content);

    public Task DeleteAsync(string channel) => files.DeleteAsync(channel);

    public Task<byte[]?> ReadAsync(string appId, string channel) => Task.Run(async () =>
    {
        // A stranger could use the id of an app that is not installed.
        if (!BridgeTrust.IsTrusted(context, appId))
        {
            return null;
        }

        try
        {
            using var stream = context.ContentResolver?.OpenInputStream(BridgeProvider.UriOf(appId, channel));
            if (stream is null)
            {
                return null;
            }

            using var content = new MemoryStream();
            await stream.CopyToAsync(content).ConfigureAwait(false);
            return content.ToArray();
        }
        catch (Exception exception) when (exception is Java.Lang.Throwable or IOException)
        {
            // Nothing there, an older version without the bridge, or it does not trust this app.
            return null;
        }
    });

    public Task<IReadOnlyList<string>> CheckSetupAsync(IReadOnlyList<string> otherApps)
    {
        var problems = new List<string>();
        if (appId != context.PackageName)
        {
            problems.Add($"On Android the app id has to be the package name “{context.PackageName}”, not “{appId}”.");
        }

        foreach (var other in otherApps)
        {
            if (BridgeTrust.CertificatesOf(context, other) is not { Count: > 0 } certificates)
            {
                problems.Add($"“{other}” is not installed, or AndroidManifest.xml lacks <queries><package android:name=\"{other}\" /></queries>.");
            }
            else if (!BridgeTrust.IsTrusted(context, other))
            {
                problems.Add($"“{other}” is signed with another key. If it is yours, add {string.Join(" or ", certificates)} to the meta-data “{BridgeTrust.MetaData}” in AndroidManifest.xml. The other app needs the key of this one in the same way.");
            }
        }

        return Task.FromResult<IReadOnlyList<string>>(problems);
    }
}
