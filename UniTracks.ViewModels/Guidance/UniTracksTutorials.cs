using AgredoApplication.Tutorial;

namespace UniTracks.ViewModels.Guidance;

/// <summary>The tours, the tips and the first steps.</summary>
public static class UniTracksTutorials
{
    public const string StartTour = "start";
    public const string CityTour = "city";
    public const string DefenseTour = "defense";
    public const string CampTour = "camp";
    public const string FirstSteps = "first-steps";

    /// <summary>With fewer trips a filter has nothing to do.</summary>
    public const int TripsBeforeFilter = 5;

    // Only a touch screen can swipe, and only phones have a lock screen with buttons.
    private static readonly When OnPhone = new(_ => OperatingSystem.IsAndroid() || (OperatingSystem.IsIOS() && !OperatingSystem.IsMacCatalyst()));

    public static TutorialPlan Create() => new()
    {
        Tours = [Start(), City(), Defense(), Camp()],
        Tips =
        [
            new Tip("lock-screen")
            {
                Target = GuidanceTargets.RecordStart,
                Title = "Handy wegstecken",
                Text = "Du kannst den Bildschirm sperren, die Aufnahme läuft weiter. Pause und Stopp findest du dann auf dem Sperrbildschirm.",
                ShowWhen = When.Happened(GuidanceEvents.RecordingStarted) & OnPhone,
            },
            new Tip("compare")
            {
                Target = GuidanceTargets.TripCompare,
                Title = "Wie warst du beim letzten Mal?",
                Text = "UniTracks erkennt Trips auf derselben oder einer ähnlichen Strecke und stellt sie nebeneinander.",
                ShowWhen = When.Happened(GuidanceEvents.TripRecorded, 2) & When.Never(GuidanceEvents.CompareOpened),
            },
            new Tip("charts")
            {
                Target = GuidanceTargets.TripStats,
                Title = "Da steckt noch mehr drin",
                Text = "Tippe auf die Karte mit den Werten: Dahinter liegen Diagramme, Kilometer-Zeiten und Bestzeiten. Ein Tipp auf die Landkarte blendet die Werte aus.",
                ShowWhen = When.Never(GuidanceEvents.ChartsOpened),
            },
            new Tip("select-runs")
            {
                Target = GuidanceTargets.CompareSelect,
                Title = "Mehrere Läufe zugleich",
                Text = "Hiermit wählst du zwei bis acht Trips aus und siehst sie zusammen auf einer Karte und in einem Diagramm.",
                ShowWhen = When.Never(GuidanceEvents.RunsSelected),
            },
            new Tip("swipe")
            {
                Target = GuidanceTargets.TripsTitle,
                Title = "Umbenennen und löschen",
                Text = "Wische einen Trip nach links, um ihn umzubenennen oder zu löschen.",
                ShowWhen = When.Happened(GuidanceEvents.TripRecorded) & When.Never(GuidanceEvents.TripManaged) & OnPhone,
            },
            new Tip("filter")
            {
                Target = GuidanceTargets.TripsFilter,
                Title = "Schneller finden",
                Text = "Zeige nur, was du suchst: nach Sportart, Zeitraum, Dauer oder Länge.",
                ShowWhen = When.Happened(GuidanceEvents.TripRecorded, TripsBeforeFilter) & When.Never(GuidanceEvents.FilterUsed),
            },
            new Tip("sync")
            {
                Target = GuidanceTargets.SettingsSync,
                Title = "Handy und PC auf demselben Stand",
                Text = "Hier gleichst du deine Trips mit einem anderen Gerät ab: direkt über dein WLAN, ohne Konto und ohne Cloud.",
                ShowWhen = When.Never(GuidanceEvents.SyncOpened),
            },
            new Tip("backup")
            {
                Target = GuidanceTargets.SettingsBackup,
                Title = "Mach ab und zu eine Kopie",
                Text = "Deine Trips liegen nur auf diesem Gerät. Eine gespeicherte Kopie kannst du später wieder importieren.",
                ShowWhen = When.Happened(GuidanceEvents.TripRecorded, TripsBeforeFilter) & When.Never(GuidanceEvents.BackupMade),
            },
        ],
        Checklists =
        [
            new Checklist(
                FirstSteps,
                new ChecklistItem("record", When.Happened(GuidanceEvents.TripRecorded)) { Title = "Einen Trip aufzeichnen", Route = TabRoutes.Record },
                new ChecklistItem("open", When.Happened(GuidanceEvents.TripOpened)) { Title = "Die Route auf der Karte ansehen" },
                new ChecklistItem("compare", When.Happened(GuidanceEvents.CompareOpened)) { Title = "Einen Trip vergleichen" },
                new ChecklistItem("game", When.Happened(GuidanceEvents.GameOpened)) { Title = "Ein Spiel ausprobieren", Route = TabRoutes.Game })
            {
                Title = "Erste Schritte",
                DoneText = "Alles ausprobiert. Viel Spaß auf deinen Strecken!",
                ShowWhen = When.Happened(GuidanceEvents.WelcomeDone) | When.Happened(GuidanceEvents.WelcomeSkipped),
            },
        ],
    };

    private static Tour Start() => new(
        StartTour,
        new TourStep("trips")
        {
            Title = "Hier landen deine Trips",
            Text = "Jede Aufnahme wird eine Karte mit Strecke, Zeit und Tempo. Tippst du sie an, siehst du die Route.",
        },
        new TourStep("type")
        {
            Route = TabRoutes.Record,
            Target = GuidanceTargets.RecordType,
            Title = "Erst die Sportart",
            Text = "Damit wird der nächste Trip gespeichert. Was du zuletzt genutzt hast, liegt gleich darunter.",
        },
        new TourStep("start")
        {
            Target = GuidanceTargets.RecordStart,
            Title = "Dann los",
            Text = "Dieser Knopf startet und pausiert die Aufnahme. Der kleinere links daneben beendet den Trip.",
        },
        new TourStep("coins")
        {
            Route = TabRoutes.Game,
            Target = GuidanceTargets.GameCoins,
            Title = "Kilometer werden Münzen",
            Text = "Für Trips und Erfolge bekommst du Münzen. Damit baust du hier eine Stadt oder verteidigst deinen Trail.",
        },
        new TourStep("more")
        {
            Route = TabRoutes.Trips,
            Title = "Alles Weitere",
            Text = "Profil, Statistiken und Einstellungen findest du im Tab »User«. In den Einstellungen gibt es auch die Hilfe und diese Einführung.",
        })
    {
        StartWhen = When.Happened(GuidanceEvents.WelcomeDone),
    };

    private static Tour City() => new(
        CityTour,
        new TourStep("coins")
        {
            Target = GuidanceTargets.CityCoins,
            Title = "Deine Münzen",
            Text = "Alle Spiele teilen sich dieses Konto. Neue Münzen verdienst du nur draußen.",
        },
        new TourStep("shop")
        {
            Target = GuidanceTargets.CityShop,
            Title = "Gebäude aussuchen",
            Text = "Tippe ein Gebäude an. Blasse Einträge werden mit einem höheren Level frei.",
        },
        new TourStep("map")
        {
            Target = GuidanceTargets.CityMap,
            Title = "Und hinstellen",
            Text = "Tippe danach auf ein freies Feld.",
        },
        new TourStep("demolish")
        {
            Target = GuidanceTargets.CityDemolish,
            Title = "Verbaut?",
            Text = "Damit reißt du Gebäude wieder ab und bekommst die Hälfte der Münzen zurück.",
        })
    {
        StartWhen = When.Always,
    };

    private static Tour Defense() => new(
        DefenseTour,
        new TourStep("energy")
        {
            Target = GuidanceTargets.DefenseEnergy,
            Title = "Energie baut Türme",
            Text = "Jede Welle bringt neue Energie, und zwar mehr, je aktiver du bist. Fehlt dir welche, kaufst du sie daneben für Münzen.",
        },
        new TourStep("shop")
        {
            Target = GuidanceTargets.DefenseShop,
            Title = "Türme aufstellen",
            Text = "Wähle einen Turm und tippe auf ein Feld neben dem Weg. Er greift von allein an.",
        },
        new TourStep("wave")
        {
            Target = GuidanceTargets.DefenseWave,
            Title = "Die Mücken kommen",
            Text = "Erst wenn du bereit bist, startest du hier die nächste Welle.",
        })
    {
        // Before that the choice of the map covers everything.
        StartWhen = When.Happened(GuidanceEvents.DefenseStarted),
    };

    private static Tour Camp() => new(
        CampTour,
        new TourStep("supplies")
        {
            Target = GuidanceTargets.CampSupplies,
            Title = "Dein Lager arbeitet weiter",
            Text = "Auch bei geschlossener App kommen jede Stunde Vorräte dazu. Je aktiver du bist, desto schneller.",
        },
        new TourStep("collect")
        {
            Target = GuidanceTargets.CampCollect,
            Title = "Einsammeln",
            Text = "Ist das Lager voll, kommt nichts mehr dazu. Hol die Vorräte also regelmäßig ab.",
        },
        new TourStep("modules")
        {
            Target = GuidanceTargets.CampModules,
            Title = "Ausbauen",
            Text = "Mit Vorräten baust du das Lager aus: für mehr Platz und mehr Tempo.",
        })
    {
        StartWhen = When.Always,
    };
}
