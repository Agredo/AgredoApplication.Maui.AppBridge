using System.Text.Json.Serialization.Metadata;

namespace AgredoApplication.AppBridge;

/// <summary>
/// A list that one app leaves for others. Both sides need the same name and the same properties in <typeparamref name="T"/>.
/// Properties that the other side does not know are ignored, so adding one is safe.
/// </summary>
/// <param name="Name">Lower case letters, digits, dots, hyphens and underscores.</param>
/// <param name="Json">How an item is written, from a <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>.</param>
public sealed record BridgeChannel<T>(string Name, JsonTypeInfo<T> Json);

/// <summary>What another app has left in a channel.</summary>
/// <param name="PublishedAt">When the other app wrote the list, not when the items happened.</param>
public sealed record BridgeSnapshot<T>(DateTimeOffset PublishedAt, IReadOnlyList<T> Items);

/// <summary>An app that has announced itself.</summary>
/// <param name="SeenAt">When it did that last.</param>
public sealed record BridgeApp(string Id, string Name, string Version, DateTimeOffset SeenAt);
