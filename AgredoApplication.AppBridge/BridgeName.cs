namespace AgredoApplication.AppBridge;

/// <summary>App ids and channel names become names of files and folders, so nothing in them may lead somewhere else.</summary>
public static class BridgeName
{
    public static bool IsValid(string? name) =>
        name is { Length: > 0 and <= 100 }
        && name.All(letter => letter is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-' or '_')
        && !name.StartsWith('.')
        && !name.EndsWith('.')
        && !name.Contains("..");

    public static string Check(string name) =>
        IsValid(name) ? name : throw new ArgumentException($"“{name}” must consist of lower case letters, digits, dots, hyphens and underscores.", nameof(name));
}
