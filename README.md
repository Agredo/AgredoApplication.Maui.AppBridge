# AgredoApplication.Maui.AppBridge

**English** · [Deutsch](https://github.com/Agredo/AgredoApplication.Maui.AppBridge/blob/main/README.de.md)

Lets your .NET MAUI apps leave data for each other on the same device. A training app leaves its finished workouts, a tracking app turns them into points. Without a server, an account or a network connection, and closed to the apps of others.

An app leaves a list in a *channel*. Your other apps read it whenever they like. Nobody writes into the data of somebody else, and the app that left the list does not have to be running.

## Usage

Requires .NET 11. Runs on Android 24+, iOS 15+, Mac Catalyst 15+, Windows 10.0.17763+ and plain `net11.0`.

```
dotnet add package AgredoApplication.Maui.AppBridge
```

View models and services in projects of their own only need `AgredoApplication.AppBridge`, which does not know MAUI.

**1. Register it** with an id for your app. On Android the id has to be the package name, so it is best to use that everywhere:

```csharp
builder.UseAgredoAppBridge("com.example.training", options => options.AppleGroup = "group.com.example.shared");
```

**2. Describe the channel**, the same in both apps:

```csharp
public sealed record Workout(Guid Id, DateTimeOffset FinishedAt, int Seconds);

[JsonSerializable(typeof(Workout))]
internal sealed partial class WorkoutJson : JsonSerializerContext;

public static readonly BridgeChannel<Workout> Workouts = new("workouts", WorkoutJson.Default.Workout);
```

**3. Leave something** in one app:

```csharp
await bridge.PublishAsync(Workouts, workouts); // Replaces what was there.
await bridge.WithdrawAsync(Workouts);          // Takes it back.
```

**4. Read it** in the other:

```csharp
if (await bridge.ReadAsync(Workouts, "com.example.training") is { } found)
{
    // found.Items, found.PublishedAt
}
```

`bridge` is an `IAppBridge`. Reading never fails because of the other app. It returns null if that app is not there, has left nothing, or has left something that cannot be read.

**5. Set up the systems** as described below, and let the app tell you what is missing:

```csharp
foreach (var problem in await bridge.CheckSetupAsync("com.example.training"))
{
    Debug.WriteLine(problem);
}
```

## Setup per system

### Windows

Packages of the same publisher share a folder. Declare it in the `Package.appxmanifest` of every app, inside `<Package>` and after `<Capabilities>`:

```xml
<Extensions>
  <Extension Category="windows.publisherCacheFolders">
    <PublisherCacheFolders>
      <Folder Name="AppBridge" />
    </PublisherCacheFolders>
  </Extension>
</Extensions>
```

`Publisher` in `<Identity>` has to be the same in all apps. In the Microsoft Store it is, if they belong to the same account.

An app without a package, for example started with `dotnet run`, uses a folder below `%LOCALAPPDATA%` instead. So it does not see what a packaged app leaves. Start both apps the same way when you try it out.

### iPhone, iPad and Mac

1. Create an app group in your Apple developer account and add it to the App IDs of all apps.
2. Renew the provisioning profiles.
3. Add the group to the `Entitlements.plist` of every app:

```xml
<key>com.apple.security.application-groups</key>
<array>
  <string>group.com.example.shared</string>
</array>
```

### Android

There is no common folder here. Every app keeps its lists itself and hands them out through a content provider, which comes with the package. Android starts the app in the background for that if necessary.

The app that reads names the other one in its `AndroidManifest.xml`, or else Android hides it:

```xml
<queries>
  <package android:name="com.example.training" />
</queries>
```

Apps signed with the same key trust each other. If yours have keys of their own, both need the fingerprint of the other one inside `<application>`:

```xml
<meta-data
  android:name="AgredoApplication.AppBridge.TrustedCertificates"
  android:value="AB:CD:…, 12:34:…" />
```

It is the SHA-256 fingerprint of the certificate that users get the app with. With Play App Signing you find it in the Play Console under “App signing key certificate”. `CheckSetupAsync` also names the fingerprint of an installed app.

## Good to know

**Give every item a fixed id.** An app always leaves its whole list, so the other one sees the same items again and again. With an id it can tell which ones it already knows.

**Keep what you need.** The channel is for handing over, not for storing. Depending on the system it disappears with the app that left it:

| System | After the app that left the list is deleted |
|---|---|
| Android | the list is gone |
| iPhone, iPad, Mac | it stays until the last app of the group is deleted |
| Windows | it stays until the last app of the publisher is deleted |

**Ask the user.** An app should only leave something once its user has switched that on. `FindAsync` helps to offer the switch only to those who have the other app:

```csharp
await bridge.AnnounceAsync();                                  // At the start of every app
var other = await bridge.FindAsync("com.example.tracking");    // Name, version and when it was last here
```

On Apple devices and Windows an app still shows up after it was deleted. Look at `SeenAt` where that matters.

**Changing a channel.** Properties that the other app does not know yet are ignored, so you can add some. For everything else use a new name, such as `workouts2`, and leave both for a while.

**Security.** Apps of other developers cannot read the channel. On Windows this does not hold for ordinary desktop programs, which can open all files of their user. So do not leave passwords or keys.

**Tests and other places.** Register your own `IBridgeStore` before `UseAgredoAppBridge`, or use `FolderBridgeStore` with a folder of your choice.

## Structure

```
AgredoApplication.AppBridge        → channels, lists and the store in a folder, no user interface
AgredoApplication.Maui.AppBridge   → the shared place of every system, registration
AgredoApplication.AppBridge.Tests  → xUnit v3
samples/AppBridge.Sample           → one project, two apps that leave notes for each other
```

Build the sample once as it is and once with `-p:SampleApp=Two`, and start both.

## Publishing

Every merged pull request publishes both packages on nuget.org and creates a GitHub release. By default 0.1.0 is followed by 0.1.1. The labels `minor` and `major` raise that part instead, `no-release` publishes nothing, and changes to documentation alone publish nothing either. The workflow can also be started by hand.

## License

[MIT](https://github.com/Agredo/AgredoApplication.Maui.AppBridge/blob/main/LICENSE)
