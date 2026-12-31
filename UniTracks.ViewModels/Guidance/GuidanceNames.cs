namespace UniTracks.ViewModels.Guidance;

/// <summary>What the app reports to the tutorials. Tours, tips and the first steps react to these names.</summary>
public static class GuidanceEvents
{
    public const string WelcomeDone = "welcome.done";
    public const string WelcomeSkipped = "welcome.skipped";
    public const string RecordingStarted = "recording.started";
    public const string TripRecorded = "trip.recorded";
    public const string TripOpened = "trip.opened";
    public const string TripManaged = "trip.managed";
    public const string FilterUsed = "trips.filtered";
    public const string ChartsOpened = "charts.opened";
    public const string CompareOpened = "compare.opened";
    public const string RunsSelected = "compare.selected";
    public const string GameOpened = "game.opened";
    public const string DefenseStarted = "defense.started";
    public const string BackupMade = "backup.made";
    public const string SyncOpened = "sync.opened";
}

/// <summary>Names of the elements that can be highlighted. The pages use the same names.</summary>
public static class GuidanceTargets
{
    public const string TripsTitle = "trips.title";
    public const string TripsFilter = "trips.filter";
    public const string RecordType = "record.type";
    public const string RecordStart = "record.start";
    public const string TripStats = "trip.stats";
    public const string TripCompare = "trip.compare";
    public const string CompareSelect = "compare.select";
    public const string GameCoins = "game.coins";
    public const string CityCoins = "city.coins";
    public const string CityShop = "city.shop";
    public const string CityMap = "city.map";
    public const string CityDemolish = "city.demolish";
    public const string DefenseEnergy = "defense.energy";
    public const string DefenseShop = "defense.shop";
    public const string DefenseWave = "defense.wave";
    public const string CampSupplies = "camp.supplies";
    public const string CampModules = "camp.modules";
    public const string CampCollect = "camp.collect";
    public const string SettingsBackup = "settings.backup";
    public const string SettingsSync = "settings.sync";
}

/// <summary>The tabs, as <c>AppShell.xaml</c> names them.</summary>
public static class TabRoutes
{
    public const string Trips = "//trips";
    public const string Record = "//record";
    public const string Game = "//game";
}
