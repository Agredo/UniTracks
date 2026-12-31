using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace UniTracks.ViewModels.Pages;

/// <summary>
/// Inhalte der Hilfe-Seite: Navigation, der Sport-Teil (Aufzeichnen und Tripvergleich), Profil und
/// Einstellungen, das Münzsystem, die drei Spiele und die Errungenschaften. Alle Werte sind
/// statisch aus dem Spiel-, Ökonomie- und Vergleichs-Code abgeleitet, damit die Hilfe exakt zum
/// Verhalten der App passt.
/// </summary>
public partial class HelpPageViewModel : ObservableObject
{
    public string AppName { get; } = "UniTracks";

    public string AppVersion { get; }

    public ObservableCollection<HelpSection> Sections { get; } = new();

    public HelpPageViewModel(string appVersion)
    {
        AppVersion = appVersion;
        Sections.Add(BuildNavigation());
        Sections.Add(BuildTrips());
        Sections.Add(BuildProfileAndSettings());
        Sections.Add(BuildCoins());
        Sections.Add(BuildCozyCity());
        Sections.Add(BuildTrailDefense());
        Sections.Add(BuildBaseCamp());
        Sections.Add(BuildAchievements());
    }

    private static HelpSection BuildNavigation() => new()
    {
        Title = "Navigation",
        Icon = "🧭",
        Items =
        {
            new HelpItem
            {
                Title = "Die fünf Bereiche",
                Icon = "🛤️",
                Body = "• Trips (Karte): Deine aufgezeichneten Trips, Karte und Verlauf.\n" +
                       "• Record (Aufnahme): Zeichnet einen neuen Trip per GPS auf.\n" +
                       "• User (Person): Dein Profil mit Level, Streak und Gesamtkilometern — dazu Statistiken, »Profil bearbeiten«, Einstellungen und Feedback.\n" +
                       "• Erfolge (Pokal): Deine freigeschalteten Errungenschaften.\n" +
                       "• Spiel (Gamepad): Dein Münzkonto und die Minispiele.",
            },
            new HelpItem
            {
                Title = "Wo die Nebenseiten liegen",
                Icon = "🧷",
                Body = "Statistik, Profil und Feedback erreichst du im Tab »User« über die Knöpfe unter deinem Profil. Hilfe & Anleitung, Über die App und »Was ist neu?« liegen in den Einstellungen im Abschnitt »App«.",
            },
        },
    };

    private static HelpSection BuildTrips() => new()
    {
        Title = "Trips & Vergleich",
        Icon = "🏃",
        Items =
        {
            new HelpItem
            {
                Title = "Einen Trip aufzeichnen",
                Icon = "▶️",
                Body = "Im Tab »Record« wählst du oben die Sportart: Der aktive Sport steht groß über der Steuerung, die meistgenutzten liegen als Chips darunter — der zuletzt genutzte rutscht nach vorne, die ganze Liste mit Suche steckt hinter »Alle«. Der große Knopf in der Mitte startet und pausiert die Aufnahme, der runde Knopf daneben beendet sie und ist nur aktiv, solange ein Trip offen ist. Die Farben zeigen den Zustand: grün bereit, rot während der Aufnahme, amber pausiert. Beim ersten Mal fragt die App nach Standortberechtigungen; der fertige Trip erscheint im Tab »Trips«. Die Sportart kannst du auch während der Aufnahme noch wechseln: Tippe dazu auf die große Sportart über der Steuerung — sie gilt sofort für den laufenden Trip und steht danach auch in der Trip-Liste.",
            },
            new HelpItem
            {
                Title = "Aufzeichnung vom Sperrbildschirm steuern",
                Icon = "🔒",
                Body = "Läuft ein Run, musst du das Handy nicht entsperren: Auf dem Sperrbildschirm steht eine Anzeige mit den Knöpfen Pausieren, Fortsetzen und Stoppen. Auf dem iPhone ist das die Live Activity — eine Karte mit laufender Uhr und dem Zustand »Aufnahme läuft« bzw. »Aufnahme pausiert«, die zusätzlich in der Dynamic Island erscheint. Wenn dein iPhone keine Live Activities anzeigt (Systemeinstellungen »UniTracks«), übernimmt eine stille Benachrichtigung mit denselben Knöpfen; auf Android liegen sie ebenfalls in der Benachrichtigung. In der App selbst verschwindet die Anzeige, damit sie nicht doppelt erscheint.",
            },
            new HelpItem
            {
                Title = "Laufrichtung auf der Strecke",
                Icon = "➡️",
                Body = "Auf der Strecke wandern animierte Pfeile vom Start bis zum Ziel, damit sofort klar ist, in welche Richtung gelaufen wurde. Das Ende markiert eine karierte Zielflagge.",
            },
            new HelpItem
            {
                Title = "Trip nachträglich bearbeiten",
                Icon = "✏️",
                Body = "In der Trip-Übersicht öffnet der Bearbeiten-Dialog Name, Sportart und Notiz zum Ändern. Wechselst du die Sportart, gilt der Trip ab sofort als dieser Aktivitätstyp: Vorschläge, Vergleich und Bestleistung richten sich danach neu aus, weil der Streckenabdruck mit der neuen Sportart neu berechnet wird.",
            },
            new HelpItem
            {
                Title = "Lange Trip-Liste",
                Icon = "📜",
                Body = "Die Trip-Liste zeigt die letzten 15 Trips und lädt beim Scrollen jeweils 15 weitere nach; passt der erste Block aufs Display, steht unten der Knopf »Weitere Trips laden«. Die Karten zeigen Distanz, Bewegungszeit, sportgerechtes Tempo und echte kumulierte Höhenmeter. So bleibt der Tab auch mit Hunderten von Trips schnell, weil nur die Karten gebaut werden, die du gerade siehst.",
            },
            new HelpItem
            {
                Title = "Trips filtern",
                Icon = "🔍",
                Body = "Der Knopf oben rechts in der Trip-Übersicht öffnet das Filter-Blatt. Du kannst nach Sportart, Zeitraum (Letzte 7 Tage, Letzte 30 Tage, Dieses Jahr), Dauer (unter 30 min, 30–60 min, über 60 min) und Streckenlänge (unter 5 km bis Halbmarathon+) eingrenzen. Die Sportarten erscheinen als Chips mit der Anzahl deiner Trips, damit du siehst, was sich lohnt; mehrere Sportarten, Dauern und Längen lassen sich gleichzeitig wählen und werden miteinander kombiniert, der Zeitraum bleibt eine einzelne Auswahl. Der Knopf unten im Blatt zeigt schon vor dem Übernehmen an, wie viele Trips übrig bleiben, und ist ausgegraut, wenn nichts passt. Läuft ein Filter, steht die Anzahl aktiver Filter als kleiner Zähler am Knopf, die Liste beginnt wieder bei den neuesten Trips und die leere Liste erklärt, dass ein Filter aktiv ist — »Filter zurücksetzen« hebt ihn auf. Der zuletzt gesetzte Filter bleibt über den Neustart der App erhalten.",
            },
            new HelpItem
            {
                Title = "Vergleichen starten",
                Icon = "🔀",
                Body = "Öffne einen Trip und tippe auf »Vergleichen«. Die Seite schlägt die anderen Trips in drei Gruppen vor:\n" +
                       "• »Gleiche Strecke« — dieselbe Strecke; nur diese Trips zählen zur Bestleistung und zum Trend.\n" +
                       "• »Ähnliche Strecken« — ganz oder teilweise dieselben Wege; sie werden nicht als Wiederholung gezählt.\n" +
                       "• »Vergleichbarer Umfang« — andere Strecken mit ähnlicher Distanz und ähnlichem Höhenprofil; bewusst auch mit anderem Tempo.",
            },
            new HelpItem
            {
                Title = "Mehrere Läufe auf einmal vergleichen",
                Icon = "📊",
                Body = "Du musst dich nicht auf zwei Trips beschränken: Tippe unter »Gleiche Strecke« auf »Auswählen«, markiere zwei bis acht Trips und starte mit »Auswahl vergleichen«. Der schnellste Trip wird dabei automatisch die Basis, gegen die alle anderen gerechnet werden — so siehst du über Monate hinweg, wie du dich auf derselben Runde entwickelt hast.",
            },
            new HelpItem
            {
                Title = "Wie ähnliche Strecken gefunden werden",
                Icon = "🧭",
                Body = "UniTracks legt für jeden Trip einen Streckenabdruck an: Die Strecke wird stark vereinfacht, in grobe Rasterzellen übertragen und über ihren Schwerpunkt verortet. Bei einem Vorschlag vergleicht die App deshalb nicht jede GPS-Spur mit jeder, sondern erst die billigen Merkmale — gemeinsame Rasterzellen und Streckenlänge — und prüft nur die verbleibenden Kandidaten genau auf Form und Richtung. So steht der Vorschlag auch bei vielen Trips sofort da. Warum ein Trip in der Liste steht, sagt die App jeweils in einer Zeile dazu.",
            },
            new HelpItem
            {
                Title = "Was der Vergleich zeigt",
                Icon = "📈",
                Body = "• Die Strecken übereinander auf der Karte — jeder Trip in einer eigenen Farbe und mit derselben Farbbedeutung.\n" +
                       "• Eine Rangliste nach tatsächlichem Tempo, mit Bewegungszeit und Abweichung Δ zur Basis.\n" +
                       "• Rohes Tempo und eine separat gekennzeichnete Modell-Pace; außerdem ein Diagramm mit sichtbaren Kilometer- und Tempowerten, ohne geglättete Vergleichskurve.\n" +
                       "• Exakte Kilometer-Splits für die gemeinsamen Kilometer — dort siehst du je Kilometer, wer schneller war.",
            },
            new HelpItem
            {
                Title = "Lauftyp und Fairness",
                Icon = "⚖️",
                Body = "Verglichen wird zuerst nur innerhalb desselben Aktivitätstyps: Laufen bleibt bei Laufen. »Andere Aktivitätstypen einbeziehen« nimmt etwa Walk oder Trailrun derselben Sportart dazu; Bestleistung und Trend bleiben auf deinen eigenen Typ bezogen. Roh-Pace ist die Hauptaussage, die Höhenkorrektur ist nur ein Modell. Länge, Höhenmeter, Pause, Puls und Wetter bleiben als Kontext sichtbar; relevante Unterschiede warnt die App oben im Ergebnis.",
            },
        },
    };

    private static HelpSection BuildProfileAndSettings() => new()
    {
        Title = "Profil & Einstellungen",
        Icon = "⚙️",
        Items =
        {
            new HelpItem
            {
                Title = "Profil bearbeiten",
                Icon = "👤",
                Body = "Im Tab »User« unter »Profil bearbeiten« änderst du Name, E-Mail, Größe und Gewicht. Jedes gespeicherte Gewicht bleibt als Eintrag im Verlauf erhalten, damit sich die Entwicklung nachvollziehen lässt.",
            },
            new HelpItem
            {
                Title = "Kartenstil",
                Icon = "🗺️",
                Body = "In den Einstellungen wählst du, wie die Karte aussieht: Standard (OpenStreetMap), Hell (Carto) oder Topografisch (OpenTopoMap). Unter der Auswahl steht, von wem die Kartendaten kommen.",
            },
            new HelpItem
            {
                Title = "Kompakte Trip-Karten",
                Icon = "📇",
                Body = "Unter »Trips« in den Einstellungen entscheidest du, wie viel die Trip-Liste je Eintrag zeigt. Die ausführliche Karte trägt Symbol und Farbe der Sportart, das Datum relativ (»Heute«, »Gestern«, »vor 3 Tagen«), die wichtigsten Werte und — sofern vorhanden — Wetter, Puls und Höhe. Kompakt schrumpft jeder Trip auf eine Zeile mit Strecke, Dauer und Tempo, damit deutlich mehr Trips aufs Display passen.",
            },
            new HelpItem
            {
                Title = "GPS-Glättung der Karte",
                Icon = "〰️",
                Body = "Der Schalter in den Einstellungen entscheidet, was die Karte zeichnet: aus zeigt sie die rohen GPS-Punkte inklusive Zickzack und Ausreißern, an die gefilterte und gemittelte Strecke. Distanzen und Statistiken werden immer aus der geglätteten Strecke berechnet — Rekorde und Vergleiche bleiben also stabil.",
            },
            new HelpItem
            {
                Title = "Standort im Hintergrund",
                Icon = "📍",
                Body = "Damit eine Aufzeichnung weiterläuft, wenn du die App weglegst, braucht UniTracks die Freigabe »Immer erlauben«. Android 11+ und iOS bieten sie nicht im normalen Dialog an, deshalb führt der Knopf in den Einstellungen notfalls auf die Systemseite der App.",
            },
            new HelpItem
            {
                Title = "Datenbank sichern, teilen, importieren, löschen",
                Icon = "💾",
                Body = "»In Dateien speichern« legt eine Kopie deiner Daten über den Systemdialog dorthin, wo du sie haben willst — in den Ordner Documents, auf die SD-Karte oder in einen Cloud-Ordner; von dort holst du sie mit der Dateien-App, auf den PC oder per Messenger weiter. »Datenbank teilen« schickt die Kopie direkt an eine andere App. Die laufende Datei bleibt in beiden Fällen unangetastet. Ein Import wird geprüft und erst beim nächsten Start der App übernommen, ebenso das Löschen aller Daten — deine jetzige Datenbank bleibt als Kopie im App-Ordner. Beende die App dafür im App-Umschalter vollständig und starte sie neu.",
            },
            new HelpItem
            {
                Title = "Geräte abgleichen",
                Icon = "🔄",
                Body = "Mit »Geräte abgleichen« im Abschnitt »Daten« tauschen zwei Geräte ihre Trips aus, zum Beispiel Handy und PC. Öffne die Seite auf beiden, sie müssen im selben WLAN sein. Beim ersten Mal koppelst du sie: Beide zeigen eine Zahl, und du bestätigst, dass sie gleich ist. Danach tippst du auf einem Gerät auf »Trips abgleichen« und stimmst auf dem anderen zu.\n\n" +
                       "Übertragen werden nur Trips, die auf einem der Geräte fehlen, verschlüsselt und ohne Umweg über das Internet. Gelöscht wird dabei nichts, und einzeln gelöschte Trips kommen nicht zurück. Änderungen an einem Trip, den schon beide haben, werden nicht übertragen. Profil und Spielstände bleiben auf jedem Gerät für sich, die verdienten Münzen richten sich aber wie immer nach deinen Trips.",
            },
            new HelpItem
            {
                Title = "Einführung und Tipps",
                Icon = "💡",
                Body = "Kleine Tipps erscheinen, wenn sie gerade passen, höchstens einer am Tag. Hast du einen verstanden, kommt er nicht wieder. »Einführung wiederholen« in den Einstellungen zeigt die Tour durch die App noch einmal und danach auch alle Tipps.",
            },
            new HelpItem
            {
                Title = "Hilfe, Über und Was ist neu",
                Icon = "ℹ️",
                Body = "Im Abschnitt »App« der Einstellungen findest du diese Anleitung, die Seite über die App und den Knopf »Was ist neu?«: Er zeigt dir die Versionshinweise zu dieser Version jederzeit erneut — nicht nur einmal nach einem Update.",
            },
        },
    };

    private static HelpSection BuildCoins() => new()
    {
        Title = "Münzen",
        Icon = "🪙",
        Items =
        {
            new HelpItem
            {
                Title = "So funktioniert das Münzsystem",
                Icon = "💡",
                Body = "Münzen werden nie gespeichert — der Saldo wird bei jedem Öffnen des Spiel-Bereichs automatisch aus deinen echten Trips, Errungenschaften und Level neu berechnet. Neue Aktivität erhöht ihn sofort; Ausgaben werden abgezogen. Cozy City, Trail Defense und Basislager teilen sich ein einziges Konto: Was du im einen Spiel ausgibst, fehlt sofort in den anderen. So kann das Konto nie auseinanderlaufen.",
            },
            new HelpItem
            {
                Title = "Wo du Münzen bekommst",
                Icon = "💰",
                Body = "• Startbonus: 500 🪙 für alle.\n" +
                       "• Pro Trip: 5 🪙.\n" +
                       "• Pro Kilometer: 10 🪙 × km × Anstrengungsfaktor.\n" +
                       "• Pro Level-Up: wachsend (100 × (2+3+…+Level)).\n" +
                       "• Pro Errungenschaft: 25 🪙.\n" +
                       "• Pro Training aus UniFit: 5 🪙 plus 1 🪙 pro Minute.",
            },
            new HelpItem
            {
                Title = "Trainings aus UniFit",
                Icon = "💪",
                Body = "Hast du UniFit auf demselben Gerät, zählen deine Trainings auch hier. Schalte dafür in UniFit unter Einstellungen „Punkte für UniTracks“ ein.\n\n" +
                       "• Münzen: 5 🪙 pro Training plus 1 🪙 pro Minute.\n" +
                       "• XP: 2 pro Training plus 1 pro 10 Minuten.\n" +
                       "• Streak: Ein Trainingstag ist ein aktiver Tag.\n" +
                       "• Trainings zählen ab 2 Minuten, höchstens 120 Minuten am Tag.\n\n" +
                       "UniFit gibt nur Datum und Dauer weiter, keine Übungen und keine Gewichte. Die Daten bleiben auf deinem Gerät. Was schon gezählt wurde, bleibt auch, wenn du den Schalter ausstellst oder UniFit löschst.",
            },
            new HelpItem
            {
                Title = "Anstrengungsfaktor pro Kilometer",
                Icon = "⚖️",
                Body = "• Laufen / Wandern: ×1,0 (Referenz)\n" +
                       "• Wassersport: ×1,2\n" +
                       "• Wintersport: ×0,8\n" +
                       "• Skaten: ×0,7\n" +
                       "• Indoor / Ball- & Kampfsport: ×0,5\n" +
                       "• Radfahren: ×0,3\n" +
                       "• E-Bike: ×0,1\n\n" +
                       "Beispiel: 10 km Lauf ≈ 100 🪙, 10 km Rad ≈ 30 🪙 — jeweils plus 5 🪙 pro Trip.",
            },
            new HelpItem
            {
                Title = "Wann du Münzen bekommst",
                Icon = "⏱️",
                Body = "Jeder abgeschlossene, gültige Trip, jede neu freigeschaltete Errungenschaft und jeder Levelaufstieg schlägt sich sofort im Saldo nieder — ganz automatisch, ohne manuelles Klicken.",
            },
            new HelpItem
            {
                Title = "Wie du Münzen einlöst",
                Icon = "🔄",
                Body = "• Cozy City: Gebäude bauen (15–500 🪙), Stadt erweitern (300 / 800 / 1500 🪙); Abriss erstattet 50 %.\n" +
                       "• Trail Defense: Türme freischalten (150–1000 🪙) und Energie im Lauf mit Münzen kaufen (2 🪙 pro ⚡, Paket 25 ⚡ = 50 🪙).\n" +
                       "• Basislager: Ausbaustufen der Karte (300 / 700 / 1500 🪙), des Funkgeräts (400 / 900 🪙), des Vorratskellers (300 / 700 / 1500 🪙 plus Vorräte) und der Basislager-Hütte (2000 🪙).",
            },
        },
    };

    private static HelpSection BuildCozyCity() => new()
    {
        Title = "Cozy City",
        Icon = "🏙️",
        Items =
        {
            new HelpItem
            {
                Title = "Was ist das?",
                Icon = "🌇",
                Body = "Ein gemütlicher Städtebau: Baue dir aus deinen Trips und Erfolgen eine kleine eigene Stadt. Die Stadt ist ein Raster, das du mit Gebäuden füllst.",
            },
            new HelpItem
            {
                Title = "Raster erweitern",
                Icon = "📐",
                Body = "Start: 6×6. Du kannst die Stadt erweitern — 8×8 (Level 2, 300 🪙), 10×10 (Level 4, 800 🪙), 12×12 (Level 7, 1500 🪙).",
            },
            new HelpItem
            {
                Title = "Gebäude & Preise",
                Icon = "🏗️",
                Body = "• Blumenbeet 15, Baum 20, Nadelbaum 20, Brunnen 60, Haus 80\n" +
                       "• Spielplatz 90 (Level 2), Café 100 (Level 2), Laden 120 (Level 3), Villa 150 (Level 3)\n" +
                       "• Schule 200 (Level 4), Krankenhaus 300 (Level 5)\n\n" +
                       "Prestige-Gebäude (durch Errungenschaften):\n" +
                       "• Goldene Statue 500 (100 km gesamt)\n" +
                       "• Gipfel-Kreuz 400 (Gipfelstürmer)\n" +
                       "• Marathon-Torbogen 400 (Marathon)",
            },
            new HelpItem
            {
                Title = "Abriss",
                Icon = "🧹",
                Body = "Ein Gebäude abreißen gibt dir die Hälfte (50 %) der Baukosten zurück — nützlich, um deine Stadt umzubauen.",
            },
        },
    };

    private static HelpSection BuildTrailDefense() => new()
    {
        Title = "Trail Defense",
        Icon = "🗼",
        Items =
        {
            new HelpItem
            {
                Title = "Was ist das?",
                Icon = "🛡️",
                Body = "Ein Turmverteidigungs-Spiel: Verteidige deinen Trail gegen herannahende Mückenschwärme. Du platzierst Türme, die die Gegner automatisch angreifen.",
            },
            new HelpItem
            {
                Title = "Energie (statt Münzen)",
                Icon = "⚡",
                Body = "Zum Platzieren von Türmen brauchst du Energie. Jede Welle gibt einen kleinen sportbasierten Bonus zurück: Basis 20, plus 10 je Level über 1, plus 15 je Errungenschaft, plus 5 je 10 Lebens-Kilometer — maximal 150. Start-Energie: 60. Ist sie aufgebraucht, kaufst du mit Münzen Energie nach (2 🪙 pro ⚡).",
            },
            new HelpItem
            {
                Title = "Türme freischalten",
                Icon = "🔓",
                Body = "• Mückenspray: kostenlos\n" +
                       "• Duftkerze 150 (Level 2)\n" +
                       "• Elektro-Falle 400 (Level 3)\n" +
                       "• Frosch 650 (Level 4)\n" +
                       "• Gecko 1000 (Level 5 + 100-km-Errungenschaft)",
            },
            new HelpItem
            {
                Title = "Gegner & Wellen",
                Icon = "🐝",
                Body = "Gegner: Mücke, Schnake, Wespe und die Hornisse (Boss alle 5 Wellen). Die Wellen sind endlos und werden pro Welle um 18 % Leben stärker.",
            },
            new HelpItem
            {
                Title = "Karten (Welten)",
                Icon = "🗺️",
                Body = "• Waldwiese: leicht und offen.\n" +
                       "• Park-Promenade: Level 2.\n" +
                       "• Seeufer: 3-Tage-Streak.\n" +
                       "• Altstadt-Gasse: 50 km.\n" +
                       "• Streifzug: 100 km + 7-Tage-Streak.",
            },
            new HelpItem
            {
                Title = "Leben & Rekord",
                Icon = "❤️",
                Body = "Leben sinken, wenn ein Gegner das Ende des Trails erreicht. Bei 0 Leben ist der Lauf verloren. Nur Wellen, die du ganz sauber (ohne Leck) schaffst, zählen für deinen Rekord.",
            },
        },
    };

    private static HelpSection BuildBaseCamp() => new()
    {
        Title = "Basislager",
        Icon = "🏕️",
        Items =
        {
            new HelpItem
            {
                Title = "Was ist das?",
                Icon = "⛰️",
                Body = "Ein Idle-Spiel: Dein Basislager sammelt auch dann Vorräte, wenn du die App geschlossen hast. Vorräte sind eine eigene, lagerinterne Währung — sie sind nicht handelbar und werden nicht zu Münzen.",
            },
            new HelpItem
            {
                Title = "Vorräte sammeln",
                Icon = "📦",
                Body = "Das Lager füllt sich Stunde für Stunde von allein — oben links siehst du deinen Vorratsbestand, darunter den Füllstand des Lagers. Mit »Sammeln« holst du den Füllstand in deinen Bestand; erst dort kannst du ihn für Module ausgeben. Es werden immer nur ganze Stunden ausgezahlt — eine angefangene Stunde bleibt liegen und wird beim nächsten Mal mitgezählt. Bis zu 48 Stunden werden nachgeholt, alles Ältere ist verloren (das Lager war ohnehin voll).",
            },
            new HelpItem
            {
                Title = "Wie schnell das Lager läuft",
                Icon = "📈",
                Body = "Grundtempo: 6 Vorräte pro Stunde. Dazu kommt deine echte Aktivität: 0,8 Vorräte pro Stunde für jeden gewichteten Kilometer der letzten 7 Tage (die Karte erhöht diesen Anteil um 20 % pro Stufe).",
            },
            new HelpItem
            {
                Title = "Streak & Frische",
                Icon = "🔥",
                Body = "Deine Streak erhöht das Tempo um 10 % pro Tag (bis 10 Tage, das Funkgerät um je 5 % mehr pro Stufe). Gleichzeitig verliert das Lager an Schwung, wenn du pausierst: Nach 24 Stunden ohne Trip sinkt die Leistung auf 60 %, dann 35 %, 20 % und schließlich 12 %. Der Vorratskeller hebt diese Untergrenze an (8 % / 15 % / 25 % / 40 %). Ohne einen einzigen Trip läuft das Lager mit voller Leistung.",
            },
            new HelpItem
            {
                Title = "Kapazität",
                Icon = "⛺",
                Body = "Ein frisches Lager fasst 400 Vorräte. Der Zeltplatz erhöht die Kapazität um 50 % pro Stufe (4 Stufen), die Basislager-Hütte noch einmal um 10 %. Die Grenze gilt nur fürs Lager: Ist es voll, verfallen weitere Vorräte — sammle also regelmäßig. Dein Bestand kann beliebig groß werden.",
            },
            new HelpItem
            {
                Title = "Module & Preise",
                Icon = "🧰",
                Body = "• Zeltplatz: 150 / 400 / 900 / 1800 Vorräte (Kapazität)\n" +
                       "• Kochstelle: 120 / 320 / 800 / 1900 Vorräte (Grundtempo +25 % pro Stufe)\n" +
                       "• Vorratskeller (Level 2): 600 + 300 🪙 / 1400 + 700 🪙 / 3000 + 1500 🪙 (Frische-Untergrenze)\n" +
                       "• Karte (Level 2): 300 / 700 / 1500 🪙 (Kilometer zählen mehr)\n" +
                       "• Funkgerät (Level 3): 400 / 900 🪙 (Streak zählt mehr)\n" +
                       "• Basislager-Hütte (Level 7 + 7-Tage-Streak): 2000 🪙\n" +
                       "• Gipfelfahne (Errungenschaft »Gipfelstürmer«): kostenlos",
            },
            new HelpItem
            {
                Title = "Startvorrat",
                Icon = "🎁",
                Body = "Ein neues Lager startet mit 250 Vorräten im Bestand — genug, um sofort die erste Stufe der Kochstelle zu bauen. Das Lager selbst ist dabei noch leer und beginnt beim ersten Öffnen zu füllen.",
            },
        },
    };

    private static HelpSection BuildAchievements() => new()
    {
        Title = "Errungenschaften",
        Icon = "🏆",
        Items =
        {
            new HelpItem
            {
                Title = "Alle Errungenschaften",
                Icon = "🎖️",
                Body = "• Erster Trip: 1 Trip\n" +
                       "• 10 Trips / 25 Trips\n" +
                       "• 10 km / 50 km / 100 km gesamt\n" +
                       "• Langer Trip: ein Trip über 10 km\n" +
                       "• Marathon-Bereit: ein Trip über 42,2 km\n" +
                       "• Gipfelstürmer: über 1000 m Höhe\n" +
                       "• 3-Tage-, 7-Tage- und 30-Tage-Streak\n\n" +
                       "Jede Errungenschaft bringt 25 🪙 und erhöht den Energie-Bonus in Trail Defense.",
            },
        },
    };
}
