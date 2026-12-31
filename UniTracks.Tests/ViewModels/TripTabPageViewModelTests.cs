using UniTracks.Models.Trip;
using UniTracks.Tests.ViewModels.Fakes;
using UniTracks.ViewModels.Pages.Tabs;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="TripTabPageViewModel"/>. The interesting part is <c>DeleteTripAsync</c>:
/// a trip owns its GPS points and the store has no cascade delete for them, so the points have to be
/// removed explicitly — and before the trip (finding #7).
/// </summary>
public sealed class TripTabPageViewModelTests
{
    private sealed class Fixture
    {
        public Fixture(
            Action<InMemoryRepository>? seed = null,
            Action<FakeTripFilterSettings>? seedFilters = null)
        {
            // The constructor loads the trips, so the seed has to be in place beforehand.
            seed?.Invoke(Repository);
            seedFilters?.Invoke(FilterSettings);

            ViewModel = new TripTabPageViewModel(
                Navigation,
                Popups,
                Location,
                FileSystem,
                Gps,
                Repository,
                Fingerprints,
                CardLayout,
                FilterSettings,
                DeletedTrips,
                Tutorials.Create());
        }

        public FakeNavigationService Navigation { get; } = new();

        public FakePopupNavigationService Popups { get; } = new();

        public FakeLocationService Location { get; } = new();

        public FakeFileSystem FileSystem { get; } = new();

        public FakeGpsDataStorageService Gps { get; } = new();

        public InMemoryRepository Repository { get; } = new();

        public FakeTripFingerprintService Fingerprints { get; } = new();

        public FakeTripCardLayoutSettings CardLayout { get; } = new();

        public FakeTripFilterSettings FilterSettings { get; } = new();

        public FakeDeletedTrips DeletedTrips { get; } = new();

        public TripTabPageViewModel ViewModel { get; }
    }

    private static LocationModel NewLocation(Guid tripId, double latitude) => new()
    {
        ID = Guid.NewGuid(),
        TripID = tripId,
        Latitude = latitude,
        Timestamp = DateTimeOffset.UtcNow,
    };

    /// <summary>Builds a trip together with <paramref name="locationCount"/> GPS points that point back at it.</summary>
    private static Trip NewTrip(string name, DateTimeOffset startTime, int locationCount = 0)
    {
        var trip = new Trip
        {
            ID = Guid.NewGuid(),
            Name = name,
            StartTime = startTime,
            EndTime = startTime.AddHours(1),
            Locations = new(),
        };

        for (var i = 0; i < locationCount; i++)
        {
            trip.Locations.Add(NewLocation(trip.ID, 50 + i));
        }

        return trip;
    }

    /// <summary>
    /// Seeds trips <em>and</em> their GPS points. <c>DeleteTripAsync</c> looks the points up in the
    /// repository, so putting them only on <c>trip.Locations</c> would not be enough.
    /// </summary>
    private static void SeedTrips(InMemoryRepository repository, params Trip[] trips)
    {
        repository.Seed(trips);
        repository.Seed(trips.SelectMany(trip => trip.Locations).ToArray());
    }

    /// <summary>Builds <paramref name="count"/> trips a minute apart, newest first.</summary>
    private static Trip[] NewTrips(int count)
    {
        var now = DateTimeOffset.UtcNow;
        return Enumerable.Range(0, count)
            .Select(index => NewTrip($"Trip {index}", now.AddMinutes(-index)))
            .ToArray();
    }

    /// <summary>
    /// The list must not read the GPS points: a trip carries one point per second of recording, so
    /// pulling them in for every trip made this tab slow while no card shows anything from the track.
    /// </summary>
    [Fact]
    public void Constructor_ReadsTheTripsWithoutTheirGpsPoints()
    {
        var fixture = new Fixture(repository =>
            SeedTrips(repository, NewTrip("Mit Punkten", DateTimeOffset.UtcNow, locationCount: 3)));

        var read = Assert.Single(fixture.Repository.Reads, entry => entry.EntityType == typeof(Trip));

        Assert.DoesNotContain(read.Includes, include => include.Contains("Locations"));
        Assert.Contains(read.Includes, include => include.Contains("TripType"));
    }

    /// <summary>
    /// The list shows one block and appends the next when the user reaches the end, so a card is only
    /// built for what is on screen.
    /// </summary>
    [Fact]
    public void Constructor_ShowsOnlyTheNewestBlock()
    {
        var trips = NewTrips(20);

        var fixture = new Fixture(repository => SeedTrips(repository, trips));

        Assert.Equal(TripTabPageViewModel.PageSize, fixture.ViewModel.Trips.Count);
        Assert.Equal(
            trips.Take(TripTabPageViewModel.PageSize).Select(trip => trip.ID),
            fixture.ViewModel.Trips.Select(trip => trip.ID));
        Assert.True(fixture.ViewModel.HasMoreTrips);
    }

    [Fact]
    public void Constructor_WithFewerTripsThanABlock_HasNothingMoreToLoad()
    {
        var fixture = new Fixture(repository => SeedTrips(repository, NewTrip("Einziger", DateTimeOffset.UtcNow)));

        Assert.Single(fixture.ViewModel.Trips);
        Assert.False(fixture.ViewModel.HasMoreTrips);
    }

    [Fact]
    public void LoadMoreTrips_AppendsTheRestAndThenStops()
    {
        var trips = NewTrips(20);
        var fixture = new Fixture(repository => SeedTrips(repository, trips));

        fixture.ViewModel.LoadMoreTripsCommand.Execute(null);

        Assert.Equal(trips.Select(trip => trip.ID), fixture.ViewModel.Trips.Select(trip => trip.ID));
        Assert.False(fixture.ViewModel.HasMoreTrips);

        // Nothing left to append: calling again must not duplicate what is already shown.
        fixture.ViewModel.LoadMoreTripsCommand.Execute(null);
        Assert.Equal(trips.Length, fixture.ViewModel.Trips.Count);
    }

    /// <summary>
    /// A refresh rebuilds the list from the store, so it starts at the first block again — otherwise
    /// the fresh block would be appended to the one the user had already scrolled to.
    /// </summary>
    [Fact]
    public async Task Refresh_StartsAtTheFirstBlockAgain()
    {
        var trips = NewTrips(20);
        var fixture = new Fixture(repository => SeedTrips(repository, trips));

        fixture.ViewModel.LoadMoreTripsCommand.Execute(null);
        Assert.Equal(trips.Length, fixture.ViewModel.Trips.Count);

        await fixture.ViewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(TripTabPageViewModel.PageSize, fixture.ViewModel.Trips.Count);
        Assert.True(fixture.ViewModel.HasMoreTrips);
    }

    /// <summary>
    /// A trip that was recorded or received while another page was open shows up without a refresh. Without a new
    /// trip the list keeps its place, and a running recording is not a trip yet.
    /// </summary>
    [Fact]
    public async Task RefreshIfChanged_ShowsNewTripsOnceTheyAreFinished()
    {
        var fixture = new Fixture(repository => SeedTrips(repository, NewTrips(20)));
        fixture.ViewModel.LoadMoreTripsCommand.Execute(null);

        fixture.Gps.IsTripInProgress = false;
        await fixture.ViewModel.RefreshIfChangedAsync();
        Assert.Equal(20, fixture.ViewModel.Trips.Count);

        fixture.Gps.IsTripInProgress = true;
        var trip = NewTrip("Neu", DateTimeOffset.UtcNow.AddDays(1));
        SeedTrips(fixture.Repository, trip);
        await fixture.ViewModel.RefreshIfChangedAsync();
        Assert.DoesNotContain(trip, fixture.ViewModel.Trips);

        fixture.Gps.IsTripInProgress = false;
        await fixture.ViewModel.RefreshIfChangedAsync();
        Assert.Same(trip, fixture.ViewModel.Trips[0]);
    }

    /// <summary>Otherwise the next sync with another device would bring it back.</summary>
    [Fact]
    public async Task DeleteTrip_RemembersIt()
    {
        var trip = NewTrip("Weg", DateTimeOffset.UtcNow);
        var fixture = new Fixture(repository => SeedTrips(repository, trip));

        await fixture.ViewModel.DeleteTripAsync(trip);

        Assert.Equal([trip.ID], fixture.DeletedTrips.Ids);
    }

    [Fact]
    public void Constructor_LoadsTripsNewestFirst()
    {
        var now = DateTimeOffset.UtcNow;
        var oldest = NewTrip("Aeltester", now.AddDays(-2));
        var middle = NewTrip("Mittlerer", now.AddDays(-1));
        var newest = NewTrip("Neuester", now);

        var fixture = new Fixture(repository => SeedTrips(repository, oldest, middle, newest));

        Assert.Equal(
            new[] { newest.ID, middle.ID, oldest.ID },
            fixture.ViewModel.Trips.Select(trip => trip.ID));

        Assert.Equal("test://unitracks-in-memory", fixture.ViewModel.DatabasePath);
    }

    /// <summary>
    /// The view model used to copy the GPS points of one trip into an <c>ObservableCollection</c> that
    /// no view ever bound to. That copy is gone: the map is filled by <c>TripOverviewPage</c>, which has
    /// its own view model. This pins down that a refresh does not carry points around any more.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotKeepASecondCopyOfTheTrackPoints()
    {
        var now = DateTimeOffset.UtcNow;
        var oldest = NewTrip("Aeltester", now.AddDays(-2), locationCount: 2);
        var newest = NewTrip("Neuester", now, locationCount: 5);

        var fixture = new Fixture(repository => SeedTrips(repository, oldest, newest));

        // The trips still carry their points (the store embeds them), but the view model no longer
        // keeps a second collection of one trip's points on top.
        Assert.Equal(2, fixture.ViewModel.Trips.Count);
        Assert.Null(typeof(TripTabPageViewModel).GetProperty("Locations"));
    }

    /// <summary>
    /// The trips tab re-reads the compact-card preference every time it appears, so a flip on the
    /// settings page applies without restarting the app.
    /// </summary>
    [Fact]
    public void RefreshLayoutSettings_ReReadsTheStoredPreference()
    {
        var fixture = new Fixture();

        Assert.False(fixture.ViewModel.IsCompactLayout);

        fixture.CardLayout.IsCompact = true;
        fixture.ViewModel.RefreshLayoutSettings();

        Assert.True(fixture.ViewModel.IsCompactLayout);
    }

    /// <summary>
    /// Finding #7: the points must be deleted before the trip. Deleting the trip first would leave its
    /// points behind — the foreign key is only set to NULL, not cascaded — so the database grew with
    /// every deleted trip.
    /// </summary>
    [Fact]
    public async Task DeleteTripAsync_RemovesTheLocationsBeforeTheTrip()
    {
        var now = DateTimeOffset.UtcNow;
        var doomed = NewTrip("Zu loeschen", now, locationCount: 3);
        var survivor = NewTrip("Bleibt", now.AddDays(-1), locationCount: 1);

        var fixture = new Fixture(repository => SeedTrips(repository, doomed, survivor));

        await fixture.ViewModel.DeleteTripAsync(doomed);

        var writes = fixture.Repository.Calls
            .Where(call => call.Operation is "DeleteRange" or "Delete")
            .ToList();

        Assert.Equal(2, writes.Count);
        Assert.Equal("DeleteRange", writes[0].Operation);
        Assert.Equal(typeof(LocationModel), writes[0].EntityType);
        Assert.Equal("Delete", writes[1].Operation);
        Assert.Equal(typeof(Trip), writes[1].EntityType);

        // State check: only the deleted trip's points are gone, the other trip keeps its point.
        var remaining = fixture.Repository.Rows<LocationModel>();
        Assert.Single(remaining);
        Assert.Equal(survivor.ID, remaining[0].TripID);

        Assert.DoesNotContain(fixture.ViewModel.Trips, trip => trip.ID == doomed.ID);
        Assert.Contains(fixture.ViewModel.Trips, trip => trip.ID == survivor.ID);
    }

    /// <summary>
    /// The fingerprint is derived data owned by the trip. Left behind, it would keep a deleted trip
    /// listed as a comparison candidate for the same route.
    /// </summary>
    [Fact]
    public async Task DeleteTripAsync_DropsTheFingerprint()
    {
        var now = DateTimeOffset.UtcNow;
        var doomed = NewTrip("Zu loeschen", now, locationCount: 2);
        var survivor = NewTrip("Bleibt", now.AddDays(-1), locationCount: 1);

        var fixture = new Fixture(repository => SeedTrips(repository, doomed, survivor));
        fixture.Fingerprints.Stored.Add(new() { TripID = doomed.ID });
        fixture.Fingerprints.Stored.Add(new() { TripID = survivor.ID });

        await fixture.ViewModel.DeleteTripAsync(doomed);

        Assert.Equal(new[] { doomed.ID }, fixture.Fingerprints.Removed);
        Assert.Equal(survivor.ID, Assert.Single(fixture.Fingerprints.Stored).TripID);
    }

    [Fact]
    public async Task DeleteTripAsync_WithoutLocations_DoesNotCallDeleteRange()
    {
        var trip = NewTrip("Ohne Punkte", DateTimeOffset.UtcNow);
        var fixture = new Fixture(repository => SeedTrips(repository, trip));

        await fixture.ViewModel.DeleteTripAsync(trip);

        Assert.DoesNotContain(fixture.Repository.Calls, call => call.Operation == "DeleteRange");
        Assert.Contains(fixture.Repository.Calls, call => call.Operation == "Delete");
        Assert.Empty(fixture.ViewModel.Trips);
    }

    /// <summary>
    /// Regressed in an earlier version: <c>GetTrips()</c> used to clear the point copy only inside the
    /// <c>if (Trips.Count &gt; 0)</c> branch, so the map kept showing the points of a trip that no longer
    /// existed. The copy itself is gone now, which makes the stale state impossible.
    /// </summary>
    [Fact]
    public async Task DeleteTripAsync_ForTheLastTrip_EmptiesTheList()
    {
        var trip = NewTrip("Einziger", DateTimeOffset.UtcNow, locationCount: 2);
        var fixture = new Fixture(repository => SeedTrips(repository, trip));

        Assert.Single(fixture.ViewModel.Trips);

        await fixture.ViewModel.DeleteTripAsync(trip);

        Assert.Empty(fixture.ViewModel.Trips);
        Assert.Empty(fixture.Repository.Rows<LocationModel>());
    }

    [Fact]
    public async Task RenameTripAsync_UpdatesTheNameAndReloads()
    {
        var trip = NewTrip("Alter Name", DateTimeOffset.UtcNow);
        var fixture = new Fixture(repository => SeedTrips(repository, trip));

        await fixture.ViewModel.RenameTripAsync(trip, "Neuer Name");

        Assert.Equal("Neuer Name", trip.Name);
        Assert.Equal("Neuer Name", Assert.Single(fixture.ViewModel.Trips).Name);
        Assert.Contains(fixture.Repository.Calls, call => call.Operation == "Update");
    }

    [Fact]
    public void SelectedTrip_WithATrip_NavigatesToTheTripOverviewPage()
    {
        var trip = NewTrip("Ziel", DateTimeOffset.UtcNow);
        var fixture = new Fixture(repository => SeedTrips(repository, trip));

        fixture.ViewModel.SelectedTrip = trip;

        var navigation = Assert.Single(fixture.Navigation.Navigations);
        Assert.Equal("TripOverviewPage", navigation.Route);
        Assert.Equal(trip, navigation.Parameters!["parameter"]);
    }

    [Fact]
    public void SelectedTrip_WithNull_DoesNotNavigate()
    {
        var fixture = new Fixture();

        fixture.ViewModel.SelectedTrip = null;

        Assert.Empty(fixture.Navigation.Navigations);
    }

    [Fact]
    public async Task Refresh_ReloadsTheTripsAndHidesTheIndicator()
    {
        var fixture = new Fixture();
        Assert.Empty(fixture.ViewModel.Trips);

        fixture.ViewModel.RefreshIndicatorVisible = true;
        fixture.Repository.Seed(NewTrip("Nachgeladen", DateTimeOffset.UtcNow));

        await fixture.ViewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Single(fixture.ViewModel.Trips);
        Assert.False(fixture.ViewModel.RefreshIndicatorVisible);
    }
}
