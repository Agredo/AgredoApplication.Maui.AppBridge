using System.Security.Cryptography;
using Android.Content;
using Android.Content.PM;

namespace AgredoApplication.Maui.AppBridge;

/// <summary>
/// Trusts apps that are signed with the same key as this one, and those whose certificate is in the manifest. It is in the
/// manifest and not in the options, because Android can start the provider before the app has read its options.
/// </summary>
internal static class BridgeTrust
{
    public const string MetaData = "AgredoApplication.AppBridge.TrustedCertificates";

    public static bool IsTrusted(Context context, string? package)
    {
        if (package is null || context.PackageName is not { } own)
        {
            return false;
        }

        if (package == own)
        {
            return true;
        }

        var certificates = CertificatesOf(context, package);
        return certificates.Overlaps(CertificatesOf(context, own)) || certificates.Overlaps(DeclaredIn(context, own));
    }

    /// <returns>SHA-256 as upper case letters and digits. Empty if the app is not installed or not visible for this one.</returns>
    public static HashSet<string> CertificatesOf(Context context, string package)
    {
        try
        {
            return [.. SignaturesOf(context.PackageManager!, package).Select(signature => Convert.ToHexString(SHA256.HashData(signature.ToByteArray()!)))];
        }
        catch (PackageManager.NameNotFoundException)
        {
            return [];
        }
    }

    private static IEnumerable<Signature> SignaturesOf(PackageManager packages, string package)
    {
#pragma warning disable CA1422, CS0618 // The replacements only exist on newer versions of Android.
        if (!OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            return packages.GetPackageInfo(package, PackageInfoFlags.Signatures)?.Signatures ?? [];
        }

        var signing = packages.GetPackageInfo(package, PackageInfoFlags.SigningCertificates)?.SigningInfo;
#pragma warning restore CA1422, CS0618
        return signing?.GetApkContentsSigners() ?? [];
    }

    private static IEnumerable<string> DeclaredIn(Context context, string own)
    {
#pragma warning disable CA1422, CS0618
        var value = context.PackageManager!.GetApplicationInfo(own, PackageInfoFlags.MetaData)?.MetaData?.GetString(MetaData);
#pragma warning restore CA1422, CS0618
        return (value ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(certificate => certificate.Replace(":", string.Empty).ToUpperInvariant());
    }
}
