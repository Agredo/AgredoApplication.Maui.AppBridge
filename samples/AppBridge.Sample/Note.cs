using System.Text.Json.Serialization;
using AgredoApplication.AppBridge;

namespace AppBridge.Sample;

public sealed record Note(DateTimeOffset At, string Text);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Note))]
internal sealed partial class NoteJson : JsonSerializerContext;

internal static class Bridge
{
    public const string AppleGroup = "group.com.agredoapplication.appbridge";

#if TWO
    public const string Me = "com.agredoapplication.appbridge.two";
    public const string Other = "com.agredoapplication.appbridge.one";
#else
    public const string Me = "com.agredoapplication.appbridge.one";
    public const string Other = "com.agredoapplication.appbridge.two";
#endif

    public static readonly BridgeChannel<Note> Notes = new("notes", NoteJson.Default.Note);
}
