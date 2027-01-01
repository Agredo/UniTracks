# UniTracks

Cross-Plattform Sport-Tracking-App mit **.NET 11** und **.NET MAUI** — Fokus auf Datensicherheit und Privatsphäre. Alle Daten bleiben lokal auf dem Gerät.

![Platform](https://img.shields.io/badge/platform-Android%20%7C%20iOS%20%7C%20MacCatalyst%20%7C%20Windows-4DE790)
![.NET](https://img.shields.io/badge/.NET-11-2B0B98)

## Download

- **Android:** das signierte APK steht in den [GitHub Releases](https://github.com/Agredo/UniTracks/releases/latest), ab Android 7.0.

## Features

- 📍 **GPS-Tracking** — Trips aufzeichnen mit Live-Standortdaten (Geschwindigkeit, Höhe, Genauigkeit)
- 🏷️ **85+ Trip-Typen** — von Run über Gassi gehen 🐕 bis Kayak, aus einem JSON-Seed-Katalog
- 🗺️ **Geschwindigkeits-Gradient-Route** — die Strecke färbt sich je nach Tempo: Lavender (langsam) → Mint (mittel) → Rot (schnell)
- 🧭 **Laufrichtung & Zielflagge** — animierte Richtungspfeile wandern die Strecke entlang, das Ende markiert eine schwarz-weiß karierte Zielflagge
- 🔀 **Trip-Vergleich** — ein Trip lässt sich mit gleichen oder ähnlichen Strecken vergleichen: einzeln oder mit bis zu acht Läufen gleichzeitig, mit Rangliste, Kilometer-Splits, Karte und Pace-Verlauf (Erkennung über Streckenabdruck und Schwerpunkt)
- 🔒 **Sperrbildschirm-Steuerung** — Pausieren, Fortsetzen und Stoppen direkt vom Sperrbildschirm: auf Android über die Benachrichtigung, auf iOS als Live Activity mit Karte und Dynamic Island
- 🔄 **Geräte abgleichen** — Handy, Tablet und PC tauschen ihre Trips direkt im WLAN aus: gekoppelt per Zahlencode, verschlüsselt, ohne Konto und ohne Cloud
- 👋 **Einführung, Touren & Tipps** — Fragen beim ersten Start, eine Tour durch die App und jedes Spiel, eine Liste erster Schritte und Tipps im passenden Moment
- 🆕 **Versionshinweise** — nach einem Update zeigt ein Dialog, was neu ist (gepflegt in [`whats-new.json`](UniTracks.ViewModels/Guidance/whats-new.json))
- 🏆 **Gamification** — Erfolge-Tab mit Level, XP, Streaks und Badges (Erster Trip, 10/25 Trips, Distanz-Meilensteine u. v. m.)
- 🎮 **Spiel-Tab** — Erfolge werden zur Währung: Coins verdienen durch Aktivität (10 🪙/km + 5 🪙/Trip + 25 🪙/Erfolg + 500 🪙 Startguthaben)
- 🏙️ **Cozy City Builder** — isometrische Stadt bauen, gerendert mit SkiaSharp: 11 Gebäude, Pan/Pinch-Zoom, Ghost-Preview, Drop-in-Animationen, Coin-Sparkles, Wolken, Vögel und Tag/Nacht-Zyklus
- 🗼 **Trail Defense** — Tower Defense auf dem Trail: Türme platzieren, Mückenschwärme abwehren, endlose Wellen, fünf Welten und Energie als sportbasierter Einsatz
- 🏕️ **Basislager** — Idle-Spiel: Das Lager sammelt Vorräte auch bei geschlossener App, das Tempo hängt an deiner echten Aktivität und deiner Streak; sieben Module zum Ausbauen, von Zeltplatz bis Gipfelfahne
- 🌑 **Dark 2026 Sports UI** — modernes dunkles Design mit Mint-Akzenten (#4DE790)
- 📊 **Trip-Statistiken** — Distanz, Dauer, Ø- und Max-Geschwindigkeit pro Trip; die Trip-Karten zeigen Symbol und Farbe der Sportart, das Datum relativ („Heute", „Gestern") sowie — sofern vorhanden — Wetter, Puls und Höhe, wahlweise kompakt als eine Zeile
- ✏️ **Trips bearbeiten** — Name, Sportart und Notiz lassen sich nachträglich ändern; ein Wechsel der Sportart berechnet den Streckenabdruck für Vorschläge und Vergleich neu
- 👤 **Lokale Profile** — Nutzer-Verwaltung komplett offline
- 💾 **Backup & Export** — die Datenbank per Systemdialog in Dateien speichern (Documents, SD-Karte, Cloud) oder direkt teilen, dazu Import und Löschen
- 🪟 **Adaptive UI** — 1-Spalten-Liste auf Mobile, 2 Spalten auf breiten Fenstern

Weitere geplante Features siehe [FEATURE_IDEAS.md](FEATURE_IDEAS.md) und den Citybuilder-Plan in [GAME_CITYBUILDER_PLAN.md](GAME_CITYBUILDER_PLAN.md).

## Screenshots

iOS (iPhone)

![Trips](docs/screenshots/ios-trips.jpeg)

![Record Trip](docs/screenshots/ios-record-trip.jpeg)

![Profil](docs/screenshots/ios-profile.jpeg)

Android

![Trips](docs/screenshots/android-trips.png)

![Record](docs/screenshots/android-record.png)

![Profil](docs/screenshots/android-profile.png)

![Erfolge](docs/screenshots/android-erfolge.png)

![Spiel-Tab](docs/screenshots/android-spiel.png)

![Cozy City Builder](docs/screenshots/android-city-builder.png)

![Trail Defense](docs/screenshots/android-trail-defense.png)

Windows

![Trips](docs/screenshots/windows-trips.png)

![Record](docs/screenshots/windows-record.png)

![Profil](docs/screenshots/windows-profile.png)

![Erfolge](docs/screenshots/windows-achievements.png)

![Spiel-Tab](docs/screenshots/windows-game-tab.png)

![Cozy City Builder](docs/screenshots/windows-city-builder.png)

## Versionshinweise

Nach einem Update zeigt die App einmalig, was seit der zuletzt benutzten Version neu ist, über
[AgredoApplication.Maui.WhatsNew](https://github.com/Agredo/AgredoApplication.Maui.WhatsNew). Die Inhalte stehen in
[`UniTracks.ViewModels/Guidance/whats-new.json`](UniTracks.ViewModels/Guidance/whats-new.json).

**Pflege:** Beim Versionssprung in `UniTracks.Maui/UniTracks.Maui.csproj` (`ApplicationDisplayVersion`) einen
neuen Block **oben** im `releases`-Array ergänzen: Version, Datum (`yyyy-MM-dd`), Titel und die Änderungen.
`kind` ist `feature` („Neu“), `improvement` („Verbessert“) oder `fix` („Behoben“), ein eigener `title` je Änderung
ist freiwillig. Fehlt der Block, schlägt `GuidanceTests` fehl.

```json
{
  "version": "1.0",
  "date": "2026-09-20",
  "title": "Titel der Version",
  "changes": [
    { "kind": "feature", "text": "Die Laufrichtung wird auf der Strecke angezeigt." }
  ]
}
```

## Einführung, Touren und Tipps

| Was | Wo |
|---|---|
| Fragen beim ersten Start ([Onboarding](https://github.com/Agredo/AgredoApplication.Maui.Onboarding)) | `UniTracks.ViewModels/Guidance/WelcomeFlow.cs` |
| Touren, Tipps und erste Schritte ([Tutorial](https://github.com/Agredo/AgredoApplication.Maui.Tutorial)) | `UniTracks.ViewModels/Guidance/UniTracksTutorials.cs` |
| Aussehen von beiden und der Versionshinweise | `UniTracks.Maui/GuidanceSetup.cs` |

Ein Element wird mit `tutorial:TutorialTarget.Name` in der XAML-Seite markiert, die Namen stehen in `GuidanceNames.cs`.

## Geräte abgleichen

`UniTracks.Services/Sync` tauscht Trips über [AgredoApplication.Maui.Nearby](https://github.com/Agredo/AgredoApplication.Maui.Nearby)
aus. Beide Geräte nennen die IDs ihrer Trips, danach schickt jedes, was dem anderen fehlt. Es wird nichts gelöscht
und nichts überschrieben. IDs einzeln gelöschter Trips merkt sich die App in `deleted-trips.txt`, damit sie nicht
zurückkommen. SQLite und LiteDB verstehen sich dabei, weil das Austauschformat ein eigenes ist (`SyncPackets.cs`).

## Architektur

Saubere Trennung in einzelne Projekte (Nexile-Stil), MVVM mit **CommunityToolkit.Mvvm** Source-Generatoren:

```
UniTracks.Maui            → App-Head (Composition Root, MauiProgram, Styles, Plattform-Code)
UniTracks.Maui.Views      → Pages, Tabs, Controls (XAML), Custom Controls mit [BindableProperty]
UniTracks.Maui.Services   → Plattform-Services (GPS-Listener, Dispatcher)
UniTracks.ViewModels      → ViewModels ([ObservableProperty], [RelayCommand])
UniTracks.Services        → App-Logik (Tracking, Data-Services, Gamification, Game-Services)
UniTracks.Games           → Spiele-Logik, dependency-frei; ein Ordner pro Spiel (CityBuilder/, TowerDefense/,
                            BaseCamp/), geteilter Code in Shared/ (Coin-Wirtschaft), Spiele-Katalog in Catalog/
UniTracks.Data            → Persistenz: Entity Framework Core (SQLite) + LiteDB
UniTracks.Models          → Domänen-Modelle (Trip, Location, User, Weather)
UniTracks.Core            → Basis-Abstraktionen
UniTracks.Common          → Geteilte Konstanten/Utilities
native/                   → Swift-Brücke (LiveActivityBridge) + Widget-Extension (UniTracksActivityHost)
```

Zentrale Versionsverwaltung aller Pakete in `Directory.Build.props` / `projects.props`.

## Tech-Stack

| Bereich | Technologie |
|---|---|
| Framework | .NET 11 / .NET MAUI 11 |
| MVVM | CommunityToolkit.Mvvm 8.4 + AgredoApplication.MVVM.Services |
| UI-Toolkit | CommunityToolkit.Maui 17 (Popups, Behaviors, `[BindableProperty]`-Generator) |
| Karten | Mapsui.Maui 5.2 (SkiaSharp, OpenStreetMap-Tiles) |
| Game-Rendering | SkiaSharp 3.119 (prozedurale Vektor-Sprites, isometrische Karte) |
| Datenbank | EF Core 11 (SQLite) + LiteDB |
| Plattformen | Android 24+, iOS 16+, MacCatalyst 15+, Windows 10.0.17763+ |

## Build & Run

Voraussetzung: .NET 11 SDK mit MAUI-Workload (`dotnet workload install maui`).

```bash
# Windows
dotnet build UniTracks.Maui/UniTracks.Maui.csproj -f net11.0-windows10.0.26100.0 -t:Run

# Android
dotnet build UniTracks.Maui/UniTracks.Maui.csproj -f net11.0-android -t:Run

# iOS / MacCatalyst (macOS)
dotnet build UniTracks.Maui/UniTracks.Maui.csproj -f net11.0-ios -t:Run
```

> ⚠️ Klassenbibliotheken sind `net11.0`-only — das `-f`-Flag nur auf dem App-Head (`UniTracks.Maui`) verwenden, nicht auf der Solution.

Für ein signiertes Android-APK den Keystore nach `UniTracks.Maui/unitracks.keystore` legen (Alias `unitracks`) und `pwsh -File scripts/build-android.ps1` mit gesetztem `UNITRACKS_KEYSTORE_PASSWORD` ausführen (oder lokal `UniTracks.Maui/unitracks.keystore.props` anlegen). Das Skript schreibt `dist/UniTracks-<version>-android.apk`. Auf GitHub baut `.github/workflows/android-release.yml` (Workflow **Release**) dasselbe APK sowie das signierte Windows-MSIX-Bundle, wenn ein Tag wie `v0.6.3` gepusht oder der Workflow von Hand gestartet wird; die Secrets heißen `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `WINDOWS_CERTIFICATE_BASE64` und `WINDOWS_CERTIFICATE_PASSWORD`.

### iOS Live Activity (Sperrbildschirm)

Die Karte auf dem Sperrbildschirm und in der Dynamic Island zeichnet eine Widget-Extension
([`native/UniTracksActivityHost`](native/UniTracksActivityHost)); die Knöpfe sind `LiveActivityIntent`s und
laufen dort. Weil die Extension in einem eigenen Prozess lebt, reicht die Swift-Brücke
([`native/LiveActivityBridge`](native/LiveActivityBridge)) den Tipp per Darwin-Notification an die App weiter —
nur die App kennt die laufende Aufzeichnung.

Vor jedem iOS-Build einmal bauen:

```bash
./scripts/build-liveactivity.sh device      # oder: simulator | all
```

Das Skript baut die Brücke für alle Architekturen, erzeugt das `xcframework` und legt die `.appex` unter
`UniTracks.Maui/Platforms/iOS/PlugIns/` ab; der MAUI-Build bindet beides ein. Die `Info.plist` trägt dafür
`NSSupportsLiveActivities`.

## Android-Performance: Karten, Schatten und Scroller

Scrollende Listen sind auf Android deutlich empfindlicher als auf den anderen Plattformen, weil drei
MAUI-Mechanismen bei jedem Frame zuschlagen können:

| Auslöser | Was Android dann tut |
|---|---|
| `Shadow` auf einem `Border` | `PlatformWrapperView.onDescendantInvalidated` zeichnet bei jeder Invalidierung eines Nachfahren ein weichgezeichnetes Bitmap des **ganzen** Inhalts neu |
| `Border` als **Elternknoten** eines Scrollers | `BorderHandler` legt bedingungslos einen Hardware-Layer an, der pro Frame neu gerastert wird |
| `StrokeShape` auf einem `Border` | `ContentViewGroup.Clip` ⇒ bei **jedem** `dispatchDraw` ein neuer Clip-Pfad (`GetClipPath` + `canvas.clipPath`) |

Daraus folgen drei Regeln:

1. **Kein Schatten auf Karten mit Scroller** — dafür gibt es `ScrollCardBorder` in
   [`Styles.xaml`](UniTracks.Maui/Resources/Styles/Styles.xaml).
2. **Der Kartenhintergrund darf nicht Elternknoten des Scrollers sein.** Statt

   ```xml
   <Border Style="{StaticResource ScrollCardBorder}" Padding="16">
       <ScrollView>…</ScrollView>
   </Border>
   ```

   lieber ein `Grid` mit dem `Border` als Geschwister:

   ```xml
   <Grid>
       <Border Style="{StaticResource ScrollCardBorder}" Padding="0" />
       <ScrollView Margin="16">…</ScrollView>
   </Grid>
   ```

3. **Popups erben Toolkit-Defaults.** CommunityToolkit.Maui umhüllt jedes Popup mit einem eigenen `Border`
   und gibt ihm per Default einen Schatten; dieser Border ist ein Vorfahre des Popup-Inhalts. Deshalb setzt
   [`MauiProgram`](UniTracks.Maui/MauiProgram.cs) per `SetPopupOptionsDefaults` `Shadow = null` und
   `Shape = null` — die abgerundete Karte zeichnet jeweils der popup-eigene `Border`.

**Warum die Erfolge-Ansicht trotzdem schnell ist:** Dort sitzt die `CollectionView` direkt in einem `Grid`
der Seite, ohne `Border`-Vorfahren. Beim Scrollen werden die Zellen nur neu zusammengesetzt, statt neu
gerastert zu werden.

**Nachmessen** (Gerät per USB, Debug-Build, `gfxinfo` vorher zurücksetzen):

```bash
adb shell dumpsys gfxinfo com.agredoapplication.unitracks reset
# im Popup scrollen
adb shell dumpsys gfxinfo com.agredoapplication.unitracks
```

Beim Scrollen im Popup der Versionshinweise waren es vor der Reparatur rund 66 ms pro Frame (~15 fps,
siehe Commit `57d043a`); danach meldet `gfxinfo` 2,88 % ruckelige Frames bei 832 Frames (Galaxy Tab A7,
Android 12).

## Datenschutz

UniTracks speichert **alle Daten ausschließlich lokal** auf dem Gerät. Keine Cloud, kein Tracking, keine Analyse-Drittanbieter. Ins Internet geht die App nur für Karten-Tiles (OpenStreetMap, je nach Kartenstil CARTO oder OpenTopoMap) und für Feedback, das du selbst absendest. Die vollständige [Datenschutzerklärung](docs/privacy-policy.md) gibt es auf Deutsch und Englisch.
