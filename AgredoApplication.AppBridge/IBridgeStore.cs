namespace AgredoApplication.AppBridge;

/// <summary>The place where apps leave files for each other. Every system has a different one.</summary>
public interface IBridgeStore
{
    /// <summary>False if the app is not set up for it, see <see cref="CheckSetupAsync"/>.</summary>
    bool IsAvailable { get; }

    /// <summary>Replaces the file of this app. Another app never sees a half-written one.</summary>
    Task WriteAsync(string channel, ReadOnlyMemory<byte> content);

    Task DeleteAsync(string channel);

    /// <returns>Null if the app is not there, does not trust this one, or has left nothing.</returns>
    Task<byte[]?> ReadAsync(string appId, string channel);

    /// <returns>What a developer still has to do, in English. Empty if everything is fine.</returns>
    Task<IReadOnlyList<string>> CheckSetupAsync(IReadOnlyList<string> otherApps);
}
