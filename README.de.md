# AgredoApplication.Maui.AppBridge

[English](https://github.com/Agredo/AgredoApplication.Maui.AppBridge/blob/main/README.md) · **Deutsch**

Damit können deine .NET-MAUI-Apps auf demselben Gerät Daten füreinander ablegen. Eine Trainings-App legt ihre fertigen Trainings ab, eine Tracking-App macht daraus Punkte. Ohne Server, Konto oder Netzwerk, und für die Apps anderer verschlossen.

Eine App legt eine Liste in einem *Kanal* ab. Deine anderen Apps lesen sie, wann immer sie wollen. Niemand schreibt in die Daten einer anderen App, und die App, von der die Liste stammt, muss nicht laufen.

## Verwenden

Braucht .NET 11. Läuft auf Android ab 24, iOS ab 15, Mac Catalyst ab 15, Windows ab 10.0.17763 und mit reinem `net11.0`.

```
dotnet add package AgredoApplication.Maui.AppBridge
```

ViewModels und Services in eigenen Projekten brauchen nur `AgredoApplication.AppBridge`. Das kennt MAUI nicht.

**1. Registrieren**, mit einer Id für deine App. Unter Android muss das der Paketname sein, also nimmst du ihn am besten überall:

```csharp
builder.UseAgredoAppBridge("com.example.training", options => options.AppleGroup = "group.com.example.shared");
```

**2. Den Kanal beschreiben**, in beiden Apps gleich:

```csharp
public sealed record Workout(Guid Id, DateTimeOffset FinishedAt, int Seconds);

[JsonSerializable(typeof(Workout))]
internal sealed partial class WorkoutJson : JsonSerializerContext;

public static readonly BridgeChannel<Workout> Workouts = new("workouts", WorkoutJson.Default.Workout);
```

**3. Etwas ablegen**, in der einen App:

```csharp
await bridge.PublishAsync(Workouts, workouts); // Ersetzt, was dort lag.
await bridge.WithdrawAsync(Workouts);          // Nimmt es zurück.
```

**4. Lesen**, in der anderen:

```csharp
if (await bridge.ReadAsync(Workouts, "com.example.training") is { } found)
{
    // found.Items, found.PublishedAt
}
```

`bridge` ist ein `IAppBridge`. Das Lesen scheitert nie an der anderen App. Es liefert null, wenn sie nicht da ist, nichts abgelegt hat oder etwas, das sich nicht lesen lässt.

**5. Die Systeme einrichten**, wie unten beschrieben. Was noch fehlt, sagt dir die App:

```csharp
foreach (var problem in await bridge.CheckSetupAsync("com.example.training"))
{
    Debug.WriteLine(problem);
}
```

## Einrichten pro System

### Windows

Pakete desselben Herausgebers teilen sich einen Ordner. Er gehört in die `Package.appxmanifest` jeder App, in `<Package>` und hinter `<Capabilities>`:

```xml
<Extensions>
  <Extension Category="windows.publisherCacheFolders">
    <PublisherCacheFolders>
      <Folder Name="AppBridge" />
    </PublisherCacheFolders>
  </Extension>
</Extensions>
```

`Publisher` in `<Identity>` muss in allen Apps gleich sein. Im Microsoft Store ist er das, wenn sie zum selben Konto gehören.

Eine App ohne Paket, zum Beispiel mit `dotnet run` gestartet, nimmt stattdessen einen Ordner unter `%LOCALAPPDATA%`. Sie sieht also nicht, was eine App mit Paket ablegt. Starte zum Ausprobieren beide Apps auf dieselbe Art.

### iPhone, iPad und Mac

1. Lege in deinem Apple-Entwicklerkonto eine App-Gruppe an und nimm die App-IDs aller Apps darin auf.
2. Erneuere die Provisioning-Profile.
3. Trage die Gruppe in die `Entitlements.plist` jeder App ein:

```xml
<key>com.apple.security.application-groups</key>
<array>
  <string>group.com.example.shared</string>
</array>
```

### Android

Hier gibt es keinen gemeinsamen Ordner. Jede App behält ihre Listen bei sich und gibt sie über einen Content Provider heraus, der im Paket steckt. Android startet die App dafür bei Bedarf im Hintergrund.

Die App, die liest, nennt die andere in ihrer `AndroidManifest.xml`. Sonst versteckt Android sie:

```xml
<queries>
  <package android:name="com.example.training" />
</queries>
```

Apps mit demselben Schlüssel vertrauen einander. Haben deine Apps eigene Schlüssel, braucht jede den Fingerabdruck der anderen, in `<application>`:

```xml
<meta-data
  android:name="AgredoApplication.AppBridge.TrustedCertificates"
  android:value="AB:CD:…, 12:34:…" />
```

Gemeint ist der SHA-256-Fingerabdruck des Zertifikats, mit dem die Nutzer die App bekommen. Mit der Play-App-Signatur steht er in der Play Console unter „App-Signaturschlüssel-Zertifikat“. `CheckSetupAsync` nennt den Fingerabdruck einer installierten App ebenfalls.

## Gut zu wissen

**Gib jedem Eintrag eine feste Id.** Eine App legt immer ihre ganze Liste ab, die andere sieht dieselben Einträge also immer wieder. An der Id erkennt sie, welche sie schon kennt.

**Behalte, was du brauchst.** Der Kanal ist zum Übergeben da, nicht zum Speichern. Je nach System verschwindet er mit der App, von der die Liste stammt:

| System | Nachdem die App gelöscht wurde, die die Liste abgelegt hat |
|---|---|
| Android | ist die Liste weg |
| iPhone, iPad, Mac | bleibt sie, bis die letzte App der Gruppe gelöscht wird |
| Windows | bleibt sie, bis die letzte App des Herausgebers gelöscht wird |

**Frag den Nutzer.** Eine App sollte erst etwas ablegen, wenn ihr Nutzer das eingeschaltet hat. Mit `FindAsync` bietest du den Schalter nur denen an, die auch die andere App haben:

```csharp
await bridge.AnnounceAsync();                                  // Beim Start jeder App
var other = await bridge.FindAsync("com.example.tracking");    // Name, Version und wann sie zuletzt da war
```

Auf Apple-Geräten und unter Windows taucht eine App auch noch auf, nachdem sie gelöscht wurde. Wo das wichtig ist, hilft `SeenAt`.

**Einen Kanal ändern.** Eigenschaften, die die andere App noch nicht kennt, werden übergangen. Neue kannst du also einfach ergänzen. Für alles andere nimm einen neuen Namen, etwa `workouts2`, und lege eine Zeit lang beides ab.

**Sicherheit.** Apps anderer Entwickler können den Kanal nicht lesen. Unter Windows gilt das nicht für gewöhnliche Desktop-Programme, die alle Dateien ihres Nutzers öffnen können. Lege also keine Passwörter oder Schlüssel ab.

**Tests und andere Orte.** Registriere vor `UseAgredoAppBridge` einen eigenen `IBridgeStore`, oder nimm `FolderBridgeStore` mit einem Ordner deiner Wahl.

## Aufbau

```
AgredoApplication.AppBridge        → Kanäle, Listen und die Ablage in einem Ordner, ohne Oberfläche
AgredoApplication.Maui.AppBridge   → der gemeinsame Ort jedes Systems, Registrierung
AgredoApplication.AppBridge.Tests  → xUnit v3
samples/AppBridge.Sample           → ein Projekt, zwei Apps, die sich Notizen hinterlassen
```

Baue das Beispiel einmal so, wie es ist, und einmal mit `-p:SampleApp=Two`, und starte beide.

## Veröffentlichen

Jeder gemergte Pull Request veröffentlicht beide Pakete auf nuget.org und legt ein GitHub-Release an. Auf 0.1.0 folgt normalerweise 0.1.1. Die Labels `minor` und `major` erhöhen stattdessen den jeweiligen Teil, `no-release` veröffentlicht nichts, und reine Änderungen an der Dokumentation auch nicht. Der Workflow lässt sich auch von Hand starten.

## Lizenz

[MIT](https://github.com/Agredo/AgredoApplication.Maui.AppBridge/blob/main/LICENSE)
