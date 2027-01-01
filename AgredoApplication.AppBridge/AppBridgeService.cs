using System.Text.Json;

namespace AgredoApplication.AppBridge;

public sealed class AppBridgeService : IAppBridge
{
    private const int Format = 1;
    private const string AnnouncementChannel = "app";

    private readonly IBridgeStore store;
    private readonly string name;
    private readonly string version;
    private readonly TimeProvider time;

    /// <param name="appId">The same on every system, for example “com.example.notes”.</param>
    /// <param name="name">The name that <see cref="FindAsync"/> gives other apps.</param>
    public AppBridgeService(string appId, IBridgeStore store, string name = "", string version = "", TimeProvider? time = null)
    {
        AppId = BridgeName.Check(appId);
        this.store = store;
        this.name = name;
        this.version = version;
        this.time = time ?? TimeProvider.System;
    }

    public string AppId { get; }

    public bool IsAvailable => store.IsAvailable;

    public async Task PublishAsync<T>(BridgeChannel<T> channel, IEnumerable<T> items)
    {
        CheckChannel(channel);
        await WriteAsync(channel.Name, json =>
        {
            json.WriteStartArray("items");
            foreach (var item in items)
            {
                JsonSerializer.Serialize(json, item, channel.Json);
            }

            json.WriteEndArray();
        }).ConfigureAwait(false);
    }

    public Task WithdrawAsync<T>(BridgeChannel<T> channel)
    {
        CheckChannel(channel);
        return store.DeleteAsync(channel.Name);
    }

    public async Task<BridgeSnapshot<T>?> ReadAsync<T>(BridgeChannel<T> channel, string appId)
    {
        CheckChannel(channel);
        return await ReadAsync(channel.Name, appId, (root, publishedAt) =>
        {
            var items = new List<T>();
            foreach (var element in root.GetProperty("items").EnumerateArray())
            {
                if (element.Deserialize(channel.Json) is { } item)
                {
                    items.Add(item);
                }
            }

            return new BridgeSnapshot<T>(publishedAt, items);
        }).ConfigureAwait(false);
    }

    public Task AnnounceAsync() => WriteAsync(AnnouncementChannel, json =>
    {
        json.WriteString("name", name);
        json.WriteString("version", version);
    });

    public Task<BridgeApp?> FindAsync(string appId) => ReadAsync(AnnouncementChannel, appId, (root, publishedAt) =>
        new BridgeApp(appId, root.GetProperty("name").GetString() ?? string.Empty, root.GetProperty("version").GetString() ?? string.Empty, publishedAt));

    public Task<IReadOnlyList<string>> CheckSetupAsync(params IReadOnlyList<string> otherApps) => store.CheckSetupAsync(otherApps);

    private static void CheckChannel<T>(BridgeChannel<T> channel)
    {
        if (BridgeName.Check(channel.Name) == AnnouncementChannel)
        {
            throw new ArgumentException($"“{AnnouncementChannel}” is where apps announce themselves. Please use another name.", nameof(channel));
        }
    }

    private async Task WriteAsync(string channel, Action<Utf8JsonWriter> write)
    {
        using var content = new MemoryStream();
        await using (var json = new Utf8JsonWriter(content))
        {
            json.WriteStartObject();
            json.WriteNumber("format", Format);
            json.WriteString("publishedAt", time.GetUtcNow());
            write(json);
            json.WriteEndObject();
        }

        await store.WriteAsync(channel, content.ToArray()).ConfigureAwait(false);
    }

    private async Task<TResult?> ReadAsync<TResult>(string channel, string appId, Func<JsonElement, DateTimeOffset, TResult> read)
        where TResult : class
    {
        if (await store.ReadAsync(BridgeName.Check(appId), channel).ConfigureAwait(false) is not { } content)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;

            // A later version of this package may write something else.
            return root.GetProperty("format").GetInt32() == Format ? read(root, root.GetProperty("publishedAt").GetDateTimeOffset()) : null;
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
