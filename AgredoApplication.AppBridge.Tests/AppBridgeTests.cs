using System.Text.Json.Serialization;
using Xunit;

namespace AgredoApplication.AppBridge.Tests;

public sealed record Walk(Guid Id, DateTimeOffset At, int Seconds);

public sealed record LongerWalk(Guid Id, DateTimeOffset At, int Seconds, string Place);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Walk))]
[JsonSerializable(typeof(LongerWalk))]
internal sealed partial class TestJson : JsonSerializerContext;

public sealed class AppBridgeTests : IDisposable
{
    private const string Notes = "com.example.notes";
    private const string Games = "com.example.games";

    private static readonly BridgeChannel<Walk> Walks = new("walks", TestJson.Default.Walk);
    private readonly string folder = Directory.CreateTempSubdirectory("bridge").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task Another_app_reads_what_was_published()
    {
        var walk = new Walk(Guid.NewGuid(), new DateTimeOffset(2026, 12, 31, 18, 30, 0, TimeSpan.FromHours(1)), 1800);
        await Open(Notes).PublishAsync(Walks, [walk]);

        var found = await Open(Games).ReadAsync(Walks, Notes);

        Assert.Equal([walk], found!.Items);
        Assert.Equal(walk.At.Offset, found.Items[0].At.Offset);
    }

    [Fact]
    public async Task Publishing_replaces_the_list()
    {
        var notes = Open(Notes);
        await notes.PublishAsync(Walks, Create(3));
        await notes.PublishAsync(Walks, Create(1));

        Assert.Single((await Open(Games).ReadAsync(Walks, Notes))!.Items);
    }

    [Fact]
    public async Task An_empty_list_is_something_else_than_nothing()
    {
        var notes = Open(Notes);
        Assert.Null(await Open(Games).ReadAsync(Walks, Notes));

        await notes.PublishAsync(Walks, []);
        Assert.Empty((await Open(Games).ReadAsync(Walks, Notes))!.Items);

        await notes.WithdrawAsync(Walks);
        await notes.WithdrawAsync(Walks);
        Assert.Null(await Open(Games).ReadAsync(Walks, Notes));
    }

    [Fact]
    public async Task Every_app_has_its_own_lists()
    {
        await Open(Notes).PublishAsync(Walks, Create(2));
        await Open(Games).PublishAsync(Walks, Create(5));

        Assert.Equal(2, (await Open(Games).ReadAsync(Walks, Notes))!.Items.Count);
        Assert.Equal(5, (await Open(Notes).ReadAsync(Walks, Games))!.Items.Count);
    }

    [Fact]
    public async Task The_other_app_can_be_newer()
    {
        var walk = new LongerWalk(Guid.NewGuid(), DateTimeOffset.UnixEpoch, 60, "Park");
        await Open(Notes).PublishAsync(new BridgeChannel<LongerWalk>("walks", TestJson.Default.LongerWalk), [walk]);

        Assert.Equal(walk.Id, Assert.Single((await Open(Games).ReadAsync(Walks, Notes))!.Items).Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"format":2,"publishedAt":"2026-12-31T00:00:00Z","items":[]}""")]
    [InlineData("""{"format":1,"publishedAt":"yesterday","items":[]}""")]
    [InlineData("""{"format":1,"publishedAt":"2026-12-31T00:00:00Z","items":{}}""")]
    [InlineData("""{"format":1,"publishedAt":"2026-12-31T00:00:00Z","items":[{"id":7}]}""")]
    public async Task A_broken_file_is_like_none(string content)
    {
        var file = Path.Combine(folder, Notes, "walks.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, content, TestContext.Current.CancellationToken);

        Assert.Null(await Open(Games).ReadAsync(Walks, Notes));
    }

    [Fact]
    public async Task Apps_find_each_other_after_an_announcement()
    {
        Assert.Null(await Open(Notes).FindAsync(Games));

        await Open(Games).AnnounceAsync();

        var games = await Open(Notes).FindAsync(Games);
        Assert.Equal((Games, "Test", "1.2.3"), (games!.Id, games.Name, games.Version));
        Assert.True(DateTimeOffset.UtcNow - games.SeenAt < TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../com.example.notes")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("C:")]
    [InlineData("Walks")]
    [InlineData(".hidden")]
    [InlineData("a..b")]
    public async Task Names_never_lead_to_another_folder(string name)
    {
        Assert.Throws<ArgumentException>(() => Open(name));
        await Assert.ThrowsAsync<ArgumentException>(() => Open(Notes).PublishAsync(Walks with { Name = name }, []));
        await Assert.ThrowsAsync<ArgumentException>(() => Open(Notes).ReadAsync(Walks, name));
    }

    [Fact]
    public async Task The_channel_for_announcements_is_taken() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Open(Notes).PublishAsync(Walks with { Name = "app" }, []));

    [Fact]
    public async Task Without_a_shared_folder_nothing_happens()
    {
        var bridge = new AppBridgeService(Notes, new FolderBridgeStore(Notes, null, "Add the app group."));

        await bridge.PublishAsync(Walks, Create(1));
        await bridge.WithdrawAsync(Walks);
        await bridge.AnnounceAsync();

        Assert.False(bridge.IsAvailable);
        Assert.Null(await bridge.ReadAsync(Walks, Notes));
        Assert.Equal(["Add the app group."], await bridge.CheckSetupAsync(Games));
        Assert.Empty(await Open(Notes).CheckSetupAsync(Games));
    }

    [Fact]
    public async Task Reading_while_the_other_app_writes_always_gets_a_whole_list()
    {
        var notes = Open(Notes);
        await notes.PublishAsync(Walks, Create(500));
        var writing = Task.Run(async () =>
        {
            for (var round = 0; round < 50; round++)
            {
                await notes.PublishAsync(Walks, Create(500));
            }
        }, TestContext.Current.CancellationToken);

        var games = Open(Games);
        while (!writing.IsCompleted)
        {
            // On Windows the file can be gone for a moment while it is replaced. That is “nothing”, never half a list.
            Assert.Equal(500, (await games.ReadAsync(Walks, Notes))?.Items.Count ?? 500);
        }

        await writing;
    }

    private static Walk[] Create(int count) =>
        [.. Enumerable.Range(0, count).Select(number => new Walk(Guid.NewGuid(), DateTimeOffset.UnixEpoch.AddDays(number), 60))];

    private AppBridgeService Open(string appId) => new(appId, new FolderBridgeStore(appId, folder), "Test", "1.2.3");
}
