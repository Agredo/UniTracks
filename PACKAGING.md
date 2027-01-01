# UniTracks – Paketierung (APK, MSIX, IPA)

Alles ist vorbereitet, um Installationspakete zu bauen. Vorbild sind die Apps
**Nexile** und **Finanzio** (gleiche Keystore-/Zertifikats-Konventionen).

## App-Icon & Splash

- Design: gestrichelte Route mit Startpunkt und Ziel-Pin (Grün `#22C55E` / `#4ADE80` / `#BBF7D0`)
  auf dunklem Hintergrund `#020617` – im Stil von Finanzio.
- Dateien: `UniTracks.Maui/Resources/AppIcon/appicon.svg` (Hintergrund),
  `appiconfg.svg` (Vordergrund), `Resources/Splash/splash.svg`.
- Icon- und Splash-Hintergrundfarbe in der csproj: `#020617`.

## Identitäten

| Plattform | Wert |
|---|---|
| ApplicationId | `com.agredoapplication.unitracks` |
| Windows Identity | `21006AgredoApplication.UniTracks` (wie bei Finanzio/Nexile aus dem Partner Center) |
| Publisher | `CN=B267D9E1-E6F1-4B60-B1C1-BFA75BF2BF2B` |

Name, Publisher und `PublisherDisplayName` (`Agredo Application`) stimmen mit dem Produkt im Partner Center
überein (Store-ID `9NL5QMDB8PJ3`, geprüft am 31.12.2026).

## Android APK

- Signiert mit `UniTracks.Maui/unitracks.keystore` (Alias `unitracks`). **Der Keystore liegt nur lokal
  und ist per `.gitignore` ausgeschlossen – unbedingt separat sichern!**
- Das Passwort steht nicht im Repository. Es kommt aus der lokalen Datei
  `UniTracks.Maui/unitracks.keystore.props` (per `.gitignore` ausgeschlossen) oder aus der
  Umgebungsvariable `UNITRACKS_KEYSTORE_PASSWORD`:
  ```xml
  <Project>
    <PropertyGroup>
      <UniTracksKeystorePassword>…</UniTracksKeystorePassword>
    </PropertyGroup>
  </Project>
  ```
- Signierung ist in `UniTracks.Maui.csproj` unter `Release|net11.0-android` konfiguriert.
- Bauen:
  ```bat
  build-unitracks.bat
  ```
  oder manuell:
  ```bat
  dotnet publish UniTracks.Maui\UniTracks.Maui.csproj -f net11.0-android -c Release -p:AndroidPackageFormat=apk
  ```
- Ergebnis: `dist\UniTracks-<Version>-android.apk`
- Auf macOS/Linux/Windows baut `pwsh -File scripts/build-android.ps1` dasselbe APK (mit gesetztem `UNITRACKS_KEYSTORE_PASSWORD` oder lokalem `unitracks.keystore.props`).
- Auf GitHub baut der Workflow **Release** (`.github/workflows/android-release.yml`) das signierte APK für einen Tag wie `v0.6.3` (oder per *Run workflow*) und hängt es an das GitHub Release. Der Keystore kommt aus den Repository-Secrets `ANDROID_KEYSTORE_BASE64` und `ANDROID_KEYSTORE_PASSWORD`.

## Windows MSIX

- Signaturzertifikat: Thumbprint `727E15C7BE0E2740F464383F1D81FE6314C1F357`
  (Publisher-CN aus dem Partner Center, liegt in `CurrentUser\My`).
- Publish-Profile: `UniTracks.Maui/Properties/PublishProfiles/MSIX-win-x64.pubxml`
  und `MSIX-win-arm64.pubxml` (`WindowsPackageType=MSIX`).
- Normaler F5-/Debug-Start bleibt unverpackt (`WindowsPackageType=None` in der csproj).
- Bauen (x64 **und** arm64):
  ```bat
  build-unitracks.bat
  ```
- Ergebnis: `dist\UniTracks-<Version>-x64.msix` und `dist\UniTracks-<Version>-arm64.msix`

Diese beiden Pakete sind zum direkten Installieren gedacht. Für den Store gibt es ein eigenes Bundle:

## Microsoft Store

```powershell
pwsh -File scripts\build-release.ps1
```

| Datei in `dist\` | Zweck |
|---|---|
| `UniTracks.Maui_<Version>.0_x64_arm64_bundle.msixupload` | Upload im Partner Center |
| `UniTracks.Maui_<Version>.0_x64_arm64.msixbundle` | Test auf einem eigenen Gerät |
| `UniTracks.Maui_<Version>.0_x64_arm64.cer` | Zertifikat, nur bei signiertem Bau |

- Aufbau wie bei UniFit: x64 und arm64 in einem Bundle, eingeschaltet mit `-p:UniTracksMsix=true`. .NET steckt im
  Paket, das Windows App SDK installiert der Store als Abhängigkeit mit.
- Nur `-p:Platform` setzen, nie zusätzlich `-p:PlatformTarget` oder `-p:RuntimeIdentifier`. Der Architektur-Check in
  `Directory.Build.targets` (`UNITRACKS0001`) bricht sonst ab.
- Fehlt das Zertifikat, baut das Skript unsigniert. Für den Store reicht das, weil Microsoft neu signiert.
- Auf GitHub baut der Workflow **Release** (`.github/workflows/android-release.yml`) dasselbe signierte Bundle
  und lädt `.msixbundle`, `.msixupload` und `.cer` an das GitHub Release. Das Zertifikat kommt aus den
  Repository-Secrets `WINDOWS_CERTIFICATE_BASE64` (PFX als Base64) und `WINDOWS_CERTIFICATE_PASSWORD`.
- Der Workflow **Store package** baut weiterhin ein unsigniertes Bundle und legt es als Artefakt
  `UniTracks-Store` ab.
- Texte und Datenschutz für den Store: [docs/store-listing.md](docs/store-listing.md) und
  [docs/privacy-policy.md](docs/privacy-policy.md).
- Die Berechtigung `location` im `Package.appxmanifest` ist Pflicht: Ohne sie lehnt MAUI die Standortabfrage im
  verpackten Zustand ab und es lässt sich kein Trip aufzeichnen.

### Warum das Build-Skript vor jedem MSIX-Publish aufräumt

Die referenzierten Klassenbibliotheken (`UniTracks.Services`, `UniTracks.Data`, …)
teilen einen generischen Windows-TFM-Ausgabepfad ohne RID. Ohne das Löschen von
`bin/obj\Release\net11.0-windows10.0.26100.0` würde beim zweiten Publish die
Architektur des ersten Pakets wiederverwendet (stille Fehlpaketierung).
Deshalb löscht `build-unitracks.bat` diese Ordner vor jedem Publish und setzt
`-p:PlatformTarget` als globalen Schalter, damit **alle** Projekte für die
Zielarchitektur kompilieren.

## iOS IPA (nur auf einem Mac)

1. Im Apple Developer Portal für `com.agredoapplication.unitracks`:
   - **Distribution-Zertifikat** (Apple Distribution) erstellen,
   - **App-Store-Provisioning-Profil** erstellen,
   - beides auf dem Mac installieren (Xcode → Settings → Accounts).
2. In `UniTracks.Maui.csproj` den kommentierten iOS-Release-Block eintragen
   (`CodesignKey` + `CodesignProvision`, Kommentar entfernen).
3. Auf dem Mac:
   ```bash
   dotnet publish UniTracks.Maui/UniTracks.Maui.csproj -f net11.0-ios -c Release
   ```
   Mit `ArchiveOnBuild=true` entsteht das IPA direkt beim Build
   (`bin/Release/net11.0-ios/.../publish/`).

## Versionsnummern

- Android/iOS: `ApplicationDisplayVersion` / `ApplicationVersion` in der csproj.
- Windows: `Version` im `Package.appxmanifest` und in `app.manifest`, immer `<ApplicationDisplayVersion>.0`
  (aktuell `0.6.3.0`). `scripts\build-release.ps1` bricht ab, wenn das nicht passt. Die vierte Stelle gehört dem Store.
- Der Store nimmt jede Paketversion nur einmal an, vor jedem neuen Upload also anheben.
- Früher stand im Manifest `1.0.0.2`. Wer so ein Paket direkt installiert hat, muss es vor der Store-Version
  deinstallieren, weil Windows sonst einen Rückschritt der Version ablehnt. Dabei gehen die Daten der App verloren,
  deshalb vorher in den Einstellungen die Datenbank sichern.
- Dateinamen der Artefakte: `VERSION` in `build-unitracks.bat`.
