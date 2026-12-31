namespace AgredoApplication.AppBridge;

/// <summary>Leaves lists for other apps of the same developer on this device and reads theirs.</summary>
public interface IAppBridge
{
    /// <summary>The id of this app. Others need it to read what this app leaves.</summary>
    string AppId { get; }

    /// <summary>False if the app is not set up for it. Then publishing does nothing and reading finds nothing.</summary>
    bool IsAvailable { get; }

    /// <summary>Replaces everything this app has left in the channel.</summary>
    Task PublishAsync<T>(BridgeChannel<T> channel, IEnumerable<T> items);

    /// <summary>Takes back what this app has left, for example after the user has switched sharing off.</summary>
    Task WithdrawAsync<T>(BridgeChannel<T> channel);

    /// <summary>Never fails because of the other app.</summary>
    /// <returns>Null if the app is not there, has left nothing, or has left something that cannot be read.</returns>
    Task<BridgeSnapshot<T>?> ReadAsync<T>(BridgeChannel<T> channel, string appId);

    /// <summary>Lets other apps find this one. Without this call they only notice it once it publishes something.</summary>
    Task AnnounceAsync();

    /// <returns>
    /// The app if it has announced itself. On Apple devices and Windows an app that was deleted afterwards still shows up,
    /// so look at <see cref="BridgeApp.SeenAt"/> where that matters.
    /// </returns>
    Task<BridgeApp?> FindAsync(string appId);

    /// <summary>For developers: what is missing in the setup.</summary>
    /// <param name="otherApps">The ids of apps this one wants to read from.</param>
    /// <returns>Empty if everything is fine.</returns>
    Task<IReadOnlyList<string>> CheckSetupAsync(params IReadOnlyList<string> otherApps);
}
