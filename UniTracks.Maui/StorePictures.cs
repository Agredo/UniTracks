using UniTracks.Data.Repository;
using UniTracks.Games.CityBuilder.Persistence;
using UniTracks.Models.Trip;
using UniTracks.Models.User;
using UniTracks.Services.Comparison;
using UniTracks.Services.Stats;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.Maui;

/// <summary>Throwaway: sample data and page selection for the store pictures.</summary>
internal static class StorePictures
{
    private static T Get<T>() where T : notnull => IPlatformApplication.Current!.Services.GetRequiredService<T>();

    public static async Task SeedAsync()
    {
        if (Environment.GetEnvironmentVariable("UNITRACKS_SEED") is null)
            return;
        Preferences.Default.Set("UniTracks.Changelog.LastSeenVersion", Environment.GetEnvironmentVariable("UNITRACKS_PAGE") == "whatsnew" ? "0.5.3" : "0.6.0");
        var repository = Get<IRepository>();
        if ((await repository.GetAllAsync<Trip>()).Any())
            return;

        await repository.Add(new User { ID = Guid.NewGuid(), Name = "Alex", Height = 178 });

        var types = (await repository.GetAllAsync<TripType>()).ToDictionary(type => type.Identifier);
        var today = DateTime.Today;
        // days ago, hour, sport, name, metres per second, route, scale
        (int Days, int Hour, string Sport, string Name, double Speed, int Route, double Scale)[] plan =
        [
            (0, 8, "run", "Bürgerpark am Morgen", 3.12, 0, 1.0),
            (1, 17, "cycling", "Feierabendtour", 6.4, 1, 2.6),
            (2, 18, "run", "Feierabend im Bürgerpark", 3.02, 0, 1.0),
            (3, 12, "walk", "Mittagspause", 1.45, 2, 0.45),
            (5, 9, "run", "Langer Lauf", 2.85, 1, 1.9),
            (7, 18, "run", "Bürgerpark locker", 2.95, 0, 1.0),
            (9, 10, "cycling", "Sonntagstour", 6.1, 1, 3.4),
            (12, 18, "run", "Bürgerpark mit Endspurt", 2.86, 0, 1.0),
            (14, 11, "hiking", "Herbstwanderung", 1.35, 2, 1.7),
            (18, 18, "run", "Runde im Bürgerpark", 2.78, 0, 1.0),
            (22, 7, "run", "Früher Start", 2.8, 2, 0.8),
            (26, 18, "run", "Erste Bürgerpark-Runde", 2.71, 0, 1.0),
        ];

        var seed = 1;
        foreach (var item in plan)
        {
            var random = new Random(seed++);
            var start = new DateTimeOffset(today.AddDays(-item.Days).AddHours(item.Hour).AddMinutes(random.Next(0, 25)));
            if (start > DateTimeOffset.Now.AddHours(-1))
                start = DateTimeOffset.Now.AddHours(-2);
            types.TryGetValue(item.Sport, out var type);
            var trip = new Trip { ID = Guid.NewGuid(), Name = item.Name, StartTime = start, EndTime = start, TripTypeId = type?.ID, TripType = type, Locations = [] };
            var points = Track(trip, item.Speed, item.Route, item.Scale, random);
            trip.Locations = points;
            trip.EndTime = points[^1].Timestamp;
            trip.Distance = TripMetrics.DistanceMeters(trip, points);
            var (moving, stopped) = TripMetricsCalculator.ComputeMovingAndStopped(points);
            trip.MovingTime = moving.TotalSeconds;
            trip.StoppedTime = stopped.TotalSeconds;
            trip.ElevationGain = TripMetricsCalculator.ComputeElevationGain(points);
            trip.MaxSpeed = points.Max(point => point.Speed);
            trip.MinSpeed = points.Min(point => point.Speed);
            trip.MaxAltitude = points.Max(point => point.Altitude);
            trip.MinAltitude = points.Min(point => point.Altitude);
            trip.AverageSpeed = TripMetrics.AverageSpeedMetersPerSecond(trip, points);
            trip.TotalTime = TripMetrics.ElapsedSeconds(trip);
            await repository.Add(trip);
        }

        (string Building, int X, int Y)[] city =
        [
            ("tree", 0, 0), ("house", 1, 0), ("flowerbed", 2, 0), ("house", 3, 0), ("pine", 4, 0), ("tree", 5, 0),
            ("house", 0, 2), ("fountain", 2, 2), ("cafe", 3, 2), ("tree", 5, 2),
            ("flowerbed", 0, 3), ("playground", 2, 3), ("flowerbed", 3, 3), ("house", 5, 3),
            ("pine", 0, 5), ("tree", 1, 5), ("house", 2, 5), ("pine", 4, 5), ("pine", 5, 5),
        ];
        foreach (var (building, x, y) in city)
            await repository.Add(new PlacedBuilding { ID = Guid.NewGuid(), BuildingId = building, X = x, Y = y, PlacedAt = DateTimeOffset.UtcNow.AddDays(-3) });
    }

    // A closed loop around the Bürgerpark in Bremen, stretched along the park.
    private static List<LocationModel> Track(Trip trip, double speed, int route, double scale, Random random)
    {
        const double centreLatitude = 53.0955, centreLongitude = 8.8300;
        var axis = (route switch { 0 => 27, 1 => 75, _ => 20 }) * Math.PI / 180;
        double a = (route == 0 ? 900 : 1050) * scale, b = (route == 0 ? 190 : 520) * scale;
        const int step = 5;
        var points = new List<LocationModel>();
        var time = trip.StartTime;
        double angle = Math.PI, wobble = random.NextDouble() * 6;
        while (angle < 3 * Math.PI)
        {
            var turn = angle - Math.PI;
            var pace = speed * (1 + 0.13 * Math.Sin(turn * 3 + wobble) + 0.05 * (random.NextDouble() - 0.5)) * (1 - 0.03 * turn / (2 * Math.PI));
            var bend = 1 + 0.10 * Math.Sin(turn * 3) + 0.05 * Math.Sin(turn * 7);
            var along = a * bend * Math.Cos(angle);
            var across = b * bend * Math.Sin(angle);
            var north = along * Math.Cos(axis) - across * Math.Sin(axis) + random.NextDouble() * 1.2;
            var east = along * Math.Sin(axis) + across * Math.Cos(axis) + random.NextDouble() * 1.2;
            points.Add(new LocationModel
            {
                ID = Guid.NewGuid(), TripID = trip.ID, Timestamp = time, Speed = pace, Accuracy = 4,
                Latitude = centreLatitude + north / 111320, Longitude = centreLongitude + east / (111320 * Math.Cos(centreLatitude * Math.PI / 180)),
                Altitude = 8 + 5 * Math.Sin(turn * 2) + 2 * Math.Sin(turn * 5),
            });
            var radius = Math.Sqrt(Math.Pow(a * Math.Sin(angle), 2) + Math.Pow(b * Math.Cos(angle), 2)) * bend;
            angle += pace * step / Math.Max(radius, 50);
            time = time.AddSeconds(step);
        }
        return points;
    }

    public static async Task OpenAsync()
    {
        try
        {
            var page = Environment.GetEnvironmentVariable("UNITRACKS_PAGE");
            var navigation = Get<AgredoApplication.MVVM.Services.Abstractions.Navigation.INavigationService>();
            var trips = (await Get<IRepository>().GetAllAsync<Trip>(trip => trip.Locations, trip => trip.TripType!)).OrderByDescending(trip => trip.StartTime).ToList();
            var laps = trips.Where(trip => trip.Name is { } name && name.Contains("Bürgerpark")).ToList();
            void Tab(int index) => Shell.Current.CurrentItem.CurrentItem = Shell.Current.Items[0].Items[index];
            switch (page)
            {
                case "overview": await navigation.ShellNavigationTo("TripOverviewPage", new Dictionary<string, object> { { "parameter", laps[0] } }); break;
                case "charts": await navigation.ShellNavigationTo("TripChartsPage", new Dictionary<string, object> { { "parameter", laps[0] } }); break;
                case "comparison": await navigation.ShellNavigationTo("TripComparisonPage", new Dictionary<string, object> { { "parameter", laps[0] }, { "others", laps.Skip(1).ToList() } }); break;
                case "achievements": Tab(3); break;
                case "settings": await navigation.ShellNavigationTo("SettingsPage", new Dictionary<string, object>()); break;
                case "sync": await navigation.ShellNavigationTo("SyncPage", new Dictionary<string, object>()); break;
                case "defense": await navigation.ShellNavigationTo("TowerDefensePage", new Dictionary<string, object>()); break;
                case "camp": await navigation.ShellNavigationTo("BaseCampPage", new Dictionary<string, object>()); break;
                case "compare": await navigation.ShellNavigationTo("TripComparePage", new Dictionary<string, object> { { "parameter", laps[0] } }); break;
                case "city": await navigation.ShellNavigationTo("CityBuilderPage", new Dictionary<string, object>()); break;
                case "user": Tab(2); break;
                case "record": Tab(1); break;
            }
        }
        catch (Exception exception)
        {
            await File.WriteAllTextAsync(Path.Combine(Path.GetTempPath(), "unitracks-pictures.txt"), exception.ToString());
        }
    }
}
