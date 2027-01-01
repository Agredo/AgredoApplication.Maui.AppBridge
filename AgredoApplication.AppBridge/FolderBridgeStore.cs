namespace AgredoApplication.AppBridge;

/// <summary>
/// A folder that all apps can open, with a folder for every app in it. The system decides which apps get in, for example
/// those of an app group.
/// </summary>
/// <param name="appId">The app that writes.</param>
/// <param name="root">Null if the system gives this app no such folder.</param>
/// <param name="missing">What to tell the developer in that case.</param>
public sealed class FolderBridgeStore(string appId, string? root, string? missing = null) : IBridgeStore
{
    private const int Attempts = 5;
    private readonly SemaphoreSlim gate = new(1, 1);

    public bool IsAvailable => root is not null;

    public async Task WriteAsync(string channel, ReadOnlyMemory<byte> content)
    {
        if (root is null)
        {
            return;
        }

        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var file = PathOf(root, appId, channel);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var draft = file + ".new";
            await File.WriteAllBytesAsync(draft, content).ConfigureAwait(false);
            await RetryAsync(() => File.Move(draft, file, overwrite: true)).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task DeleteAsync(string channel)
    {
        if (root is null)
        {
            return;
        }

        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var file = PathOf(root, appId, channel);
            if (File.Exists(file))
            {
                await RetryAsync(() => File.Delete(file)).ConfigureAwait(false);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<byte[]?> ReadAsync(string appId, string channel)
    {
        if (root is null)
        {
            return null;
        }

        var file = PathOf(root, appId, channel);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            // Allows the other app to replace the file in the meantime.
            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
            using var content = new MemoryStream();
            await stream.CopyToAsync(content).ConfigureAwait(false);
            return content.ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public Task<IReadOnlyList<string>> CheckSetupAsync(IReadOnlyList<string> otherApps) =>
        Task.FromResult<IReadOnlyList<string>>(root is null ? [missing ?? "This app has no folder that it shares with other apps."] : []);

    private static string PathOf(string root, string appId, string channel) =>
        Path.Combine(root, BridgeName.Check(appId), BridgeName.Check(channel) + ".json");

    // On Windows a virus scanner or the other app can hold the file for a moment.
    private static async Task RetryAsync(Action action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception exception) when (attempt < Attempts && exception is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(50 * attempt).ConfigureAwait(false);
            }
        }
    }
}
