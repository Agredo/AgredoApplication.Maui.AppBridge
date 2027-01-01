using AgredoApplication.AppBridge;
using Android.Content;
using Android.Database;
using Android.OS;
using Uri = Android.Net.Uri;

namespace AgredoApplication.Maui.AppBridge;

/// <summary>Hands the files of this app to other apps it trusts. Everybody else is turned away.</summary>
[ContentProvider(["${applicationId}" + Suffix], Name = "agredoapplication.appbridge.BridgeProvider", Exported = true)]
public sealed class BridgeProvider : ContentProvider
{
    private const string Suffix = ".appbridge";

    internal static string FolderOf(Context context) => System.IO.Path.Combine(context.FilesDir!.AbsolutePath, "AppBridge");

    internal static Uri UriOf(string appId, string channel) => Uri.Parse($"content://{appId}{Suffix}/{channel}")!;

    public override bool OnCreate() => true;

    public override ParcelFileDescriptor? OpenFile(Uri uri, string mode)
    {
        if (mode != "r" || Context is not { } context || !BridgeTrust.IsTrusted(context, CallingPackage))
        {
            throw new Java.Lang.SecurityException("This app does not share its data with yours.");
        }

        // BridgeName keeps the path inside the folder.
        var file = uri.PathSegments is [{ } channel] && BridgeName.IsValid(channel)
            ? new Java.IO.File(System.IO.Path.Combine(FolderOf(context), context.PackageName!, channel + ".json"))
            : null;
        return file?.Exists() == true
            ? ParcelFileDescriptor.Open(file, ParcelFileMode.ReadOnly)
            : throw new Java.IO.FileNotFoundException(uri.ToString());
    }

    public override string? GetType(Uri uri) => null;

    public override ICursor? Query(Uri uri, string[]? projection, string? selection, string[]? selectionArgs, string? sortOrder) => null;

    public override Uri? Insert(Uri uri, ContentValues? values) => null;

    public override int Update(Uri uri, ContentValues? values, string? selection, string[]? selectionArgs) => 0;

    public override int Delete(Uri uri, string? selection, string[]? selectionArgs) => 0;
}
