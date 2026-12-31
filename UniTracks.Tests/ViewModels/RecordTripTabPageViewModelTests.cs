using AgredoApplication.Tutorial;
using System.ComponentModel;
using System.Linq.Expressions;
using UniTracks.Data.Repository;
using UniTracks.Models.Constants;
using UniTracks.Models.Trip;
using UniTracks.Models.User;
using UniTracks.Services.ApplicationModel;
using UniTracks.Services.ApplicationModel.Permissions;
using UniTracks.Services.Location;
using UniTracks.Tests.ViewModels.Fakes;
using UniTracks.ViewModels.Guidance;
using UniTracks.ViewModels.Pages.Tabs;

namespace UniTracks.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="RecordTripTabPageViewModel"/>. This ViewModel carries the two regressions
/// from the app review — the permission handling (#3) and the pause/resume clock (#4) — and had no
/// coverage at all before this suite.
/// </summary>
public sealed class RecordTripTabPageViewModelTests
{
    private const string PlayIcon = ApplicationConstants.RawIconBasePath + ApplicationIconConstants.PlayIcon;
    private const string StopIcon = ApplicationConstants.RawIconBasePath + ApplicationIconConstants.StopIcon;

    /// <summary>
    /// The constructor registers a timer and calls a fire-and-forget <c>_ = LoadTripTypesAsync()</c>,
    /// so every fake has to be wired up before it is built. It deliberately does <em>not</em> stop
    /// listening any more: creating the page used to end a running recording.
    /// </summary>
    private sealed class Fixture
    {
        public Fixture(
            Action<InMemoryRepository>? seed = null,
            FakeRecordingSettings? recordingSettings = null,
            bool seedUser = true)
        {
            RecordingSettings = recordingSettings ?? new FakeRecordingSettings();
            if (seedUser)
            {
                Repository.Seed(new User { ID = Guid.NewGuid(), Name = "Testfahrer" });
            }

            seed?.Invoke(Repository);

            ViewModel = new RecordTripTabPageViewModel(
                Navigation,
                Popups,
                Location,
                Permissions,
                MainThread,
                Dispatcher,
                Repository,
                Gps,
                Remote,
                RecordingSettings,
                Tutorials.Create(out var state));
            Guidance = state;
        }

        public TutorialState Guidance { get; }

        public FakeNavigationService Navigation { get; } = new();

        public FakePopupNavigationService Popups { get; } = new();

        public FakeLocationService Location { get; } = new();

        public FakePermissions Permissions { get; } = new();

        public FakeMainThread MainThread { get; } = new();

        public FakeDispatcher Dispatcher { get; } = new();

        public InMemoryRepository Repository { get; } = new();

        public FakeGpsDataStorageService Gps { get; } = new();

        public FakeRecordingRemoteControls Remote { get; } = new();

        public FakeRecordingSettings RecordingSettings { get; }

        public RecordTripTabPageViewModel ViewModel { get; }
    }

    private static TripType NewTripType(string name) => new()
    {
        ID = Guid.NewGuid(),
        Name = name,
        Identifier = name.ToLowerInvariant(),
        Description = name,
        Category = "Test",
    };

    private static Trip NewTrip(DateTimeOffset startTime, Guid? tripTypeId = null) => new()
    {
        ID = Guid.NewGuid(),
        Name = $"Trip {startTime:yyyy-MM-dd}",
        StartTime = startTime,
        EndTime = startTime.AddHours(1),
        TripTypeId = tripTypeId,
        Locations = new(),
    };

    /// <summary>Parses the clock label's adaptive format: "mm:ss" below one hour, "h:mm:ss" above.</summary>
    private static TimeSpan ParseElapsed(string text)
    {
        var parts = text.Split(':');
        return parts.Length == 3
            ? new TimeSpan(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]))
            : new TimeSpan(0, int.Parse(parts[0]), int.Parse(parts[1]));
    }

    [Fact]
    public void Constructor_StartsIdleAndConfiguresTheClock()
    {
        var fixture = new Fixture();

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.Equal("Bereit", fixture.ViewModel.StatusText);
        Assert.Equal("00:00", fixture.ViewModel.StopWatchTime);
        Assert.Equal(PlayIcon, fixture.ViewModel.RecordIconSourceString);
        Assert.Equal("#FFFFFF", fixture.ViewModel.RecordIconColor);

        Assert.Equal(1, fixture.Dispatcher.CreateTimerCalls);
        Assert.Equal(TimeSpan.FromMilliseconds(250), fixture.Dispatcher.TimerInterval!.Value);

        // Creating the page must not touch an in-flight recording. The constructor used to stop
        // listening and finalise the trip, which silently ended a recording whenever this page was
        // re-created (every navigation, and on app start).
        Assert.Equal(0, fixture.Location.StopListeningCalls);
        Assert.Equal(0, fixture.Location.StopListeningAndDrainCalls);
        Assert.Equal(0, fixture.Gps.FinalizeTripCalls);
    }

    /// <summary>
    /// Finding #3: the permission was requested <em>after</em> <c>IsRecording</c> had already been set,
    /// so a denied permission left the page claiming "Aufnahme läuft" with a running timer while
    /// nothing was being recorded. The state must now stay idle and nothing may start.
    /// </summary>
    [Fact]
    public async Task StartListening_WithDeniedPermission_DoesNotStartRecording()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Denied;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.Equal("Standortfreigabe fehlt", fixture.ViewModel.StatusText);
        Assert.Equal(PlayIcon, fixture.ViewModel.RecordIconSourceString);
        Assert.Equal("#FFFFFF", fixture.ViewModel.RecordIconColor);

        // Neither the GPS listener nor the clock was started.
        Assert.Equal(0, fixture.Location.StartListeningCalls);
        Assert.Equal(0, fixture.Dispatcher.StartTimerCalls);

        // The permission is checked and requested before any UI state changes.
        Assert.Equal(new[] { Permission.LocationAlways }, fixture.Permissions.CheckedPermissions);
        Assert.Equal(new[] { Permission.LocationAlways }, fixture.Permissions.RequestedPermissions);

        // OperatingSystem.IsAndroid() is constant false on the net11.0 test TFM, so the Android-only
        // LocationWhenInUse fallback is unreachable here and deliberately not covered.
        Assert.DoesNotContain(Permission.LocationWhenInUse, fixture.Permissions.CheckedPermissions);
    }

    [Fact]
    public async Task StartListening_WithGrantedPermission_StartsRecording()
    {
        var tripType = NewTripType("Wandern");
        var fixture = new Fixture(repository => repository.Seed(tripType));
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);

        Assert.True(fixture.ViewModel.IsRecording);
        Assert.Equal("Aufnahme läuft", fixture.ViewModel.StatusText);
        Assert.Equal(StopIcon, fixture.ViewModel.RecordIconSourceString);
        Assert.Equal("#FF0000", fixture.ViewModel.RecordIconColor);

        Assert.Equal(1, fixture.Location.StartListeningCalls);
        Assert.Equal(1, fixture.Dispatcher.StartTimerCalls);
        Assert.Equal(tripType.ID, fixture.Gps.CurrentTripTypeId);

        Assert.Empty(fixture.Popups.ShownPopups);
    }

    /// <summary>Nobody needs a profile to record. The name is asked on the first start, and only there.</summary>
    [Fact]
    public async Task StartListening_WithoutUser_StartsRightAway()
    {
        var fixture = new Fixture(seedUser: false);
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);

        Assert.True(fixture.ViewModel.IsRecording);
        Assert.Empty(fixture.Popups.ShownPopups);
    }

    /// <summary>The first steps and several tips wait for the first trip. Without a GPS point there is none.</summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task StopListening_ReportsTheTrip(bool hasTrip, int expected)
    {
        var fixture = new Fixture();
        fixture.Gps.IsTripInProgress = hasTrip;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await fixture.ViewModel.StopListeningCommand.ExecuteAsync(null);

        Assert.Equal(1, fixture.Guidance.CountOf(GuidanceEvents.RecordingStarted));
        Assert.Equal(expected, fixture.Guidance.CountOf(GuidanceEvents.TripRecorded));
    }

    /// <summary>
    /// Finding #4: resuming used <c>Restart()</c>, which resets the elapsed time, so pausing and
    /// continuing threw the already recorded duration away. The elapsed time must survive a pause.
    /// </summary>
    [Fact]
    public async Task StartListening_AfterPause_KeepsTheElapsedTime()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        fixture.Dispatcher.RaiseTimerTick();

        var beforePause = ParseElapsed(fixture.ViewModel.StopWatchTime);
        Assert.True(beforePause >= TimeSpan.FromSeconds(1), $"Uhr lief nicht: {beforePause}.");

        // Pause: the capture is suspended but the trip stays open.
        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.False(fixture.ViewModel.IsRecording);
        Assert.True(fixture.ViewModel.IsPaused);
        Assert.Equal("Pausiert", fixture.ViewModel.StatusText);

        // A pause keeps the platform session (and with it the trip and the lock-screen controls), so
        // it must not go through the full stop path.
        Assert.Equal(1, fixture.Location.PauseListeningCalls);
        Assert.Equal(0, fixture.Location.StopListeningCalls);
        Assert.Equal(0, fixture.Location.StopListeningAndDrainCalls);

        // A pause must not finalise the trip, otherwise the recorded points would be written out.
        Assert.Equal(0, fixture.Gps.FinalizeTripCalls);

        await Task.Delay(60, TestContext.Current.CancellationToken);

        // Resume.
        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        fixture.Dispatcher.RaiseTimerTick();

        Assert.True(fixture.ViewModel.IsRecording);
        Assert.False(fixture.ViewModel.IsPaused);
        Assert.Equal(2, fixture.Dispatcher.StartTimerCalls);

        var afterResume = ParseElapsed(fixture.ViewModel.StopWatchTime);
        Assert.True(
            afterResume >= beforePause,
            $"Start() statt Restart(): die gemessene Zeit wurde zurueckgesetzt ({beforePause} -> {afterResume}).");
    }

    /// <summary>
    /// A full stop ends the recording, so the next one has to begin at zero again — <c>Stop()</c> alone
    /// keeps the elapsed time and the next recording would continue the previous clock.
    /// </summary>
    [Fact]
    public async Task StopListening_ResetsTheClockAndFinalizesTheTrip()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        fixture.Dispatcher.RaiseTimerTick();
        Assert.NotEqual("00:00", fixture.ViewModel.StopWatchTime);

        await fixture.ViewModel.StopListeningCommand.ExecuteAsync(null);

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.Equal("Bereit", fixture.ViewModel.StatusText);
        Assert.Equal("00:00", fixture.ViewModel.StopWatchTime);
        Assert.Equal("#FFFFFF", fixture.ViewModel.RecordIconColor);

        // A full stop waits for the platform drain window before the trip is closed: locations that
        // iOS still holds arrive during that window and belong to this trip.
        Assert.Equal(0, fixture.Location.StopListeningCalls);
        Assert.Equal(1, fixture.Location.StopListeningAndDrainCalls);
        Assert.Equal(1, fixture.Gps.FinalizeTripCalls);
        Assert.Equal(1, fixture.Dispatcher.StopTimerCalls);
    }

    /// <summary>
    /// Finalising only makes sense while a trip is open. Calling it unconditionally is what let a
    /// page construction end a running recording, so a stop without an open trip must stay a no-op.
    /// </summary>
    [Fact]
    public async Task StopListening_WithoutRunningTrip_DoesNotFinalize()
    {
        var fixture = new Fixture();
        fixture.Gps.IsTripInProgress = false;

        await fixture.ViewModel.StopListeningCommand.ExecuteAsync(null);

        Assert.Equal(0, fixture.Gps.FinalizeTripCalls);
        Assert.False(fixture.ViewModel.IsRecording);
    }

    private sealed class BlockingTripTypeRepository : IRepository
    {
        private readonly TripType[] availableTypes;
        private readonly TaskCompletionSource<IEnumerable<TripType>> load =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public BlockingTripTypeRepository(params TripType[] types)
        {
            availableTypes = types;
        }

        public string DatabasePath => ":memory:";

        public long DataVersion => 0;

        public void CompleteLoad() => load.TrySetResult(availableTypes);

        public async Task<IEnumerable<TEntity>> GetAllAsync<TEntity>(
            params Expression<Func<TEntity, object>>[] includes)
            where TEntity : class
        {
            if (typeof(TEntity) != typeof(TripType))
            {
                return Enumerable.Empty<TEntity>();
            }

            return (IEnumerable<TEntity>)await load.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        public Task<IEnumerable<TEntity>> GetAsync<TEntity>(
            Expression<Func<TEntity, bool>>? filter = null,
            params Expression<Func<TEntity, object>>[] includes)
            where TEntity : class =>
            Task.FromResult(Enumerable.Empty<TEntity>());

        public IEnumerable<TEntity> Get<TEntity>(
            Expression<Func<TEntity, bool>>? filter = null,
            params Expression<Func<TEntity, object>>[] includes)
            where TEntity : class => Enumerable.Empty<TEntity>();

        public Task<TEntity> Add<TEntity>(TEntity entity) where TEntity : class =>
            throw new NotSupportedException();

        public Task<TEntity> Update<TEntity>(TEntity entity) where TEntity : class =>
            throw new NotSupportedException();

        public Task Delete<TEntity>(TEntity entity) where TEntity : class =>
            throw new NotSupportedException();

        public Task DeleteRange<TEntity>(IEnumerable<TEntity> entities) where TEntity : class =>
            throw new NotSupportedException();

        public Task<TEntity?> GetByIdAsync<TEntity>(Guid id) where TEntity : class =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task Constructor_UserSelectsTypeWhileCatalogIsLoading_DoesNotRestoreOlderPreference()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var repository = new BlockingTripTypeRepository(first, second);
        var settings = new FakeRecordingSettings { LastTripTypeId = first.ID.ToString() };

        var viewModel = new RecordTripTabPageViewModel(
            new FakeNavigationService(),
            new FakePopupNavigationService(),
            new FakeLocationService(),
            new FakePermissions(),
            new FakeMainThread(),
            new FakeDispatcher(),
            repository,
            new FakeGpsDataStorageService(),
            new FakeRecordingRemoteControls(),
            settings,
            Tutorials.Create());

        viewModel.SelectedTripType = second;
        repository.CompleteLoad();

        await WaitUntilAsync(() => viewModel.TripTypes.Count == 2);

        Assert.Equal(second.ID, viewModel.SelectedTripType?.ID);
        Assert.Equal(second.ID.ToString(), settings.LastTripTypeId);
    }

    [Fact]
    public async Task Constructor_UserClearsSelectionWhileCatalogIsLoading_DoesNotRestorePreference()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var repository = new BlockingTripTypeRepository(first, second);
        var settings = new FakeRecordingSettings { LastTripTypeId = second.ID.ToString() };

        var viewModel = new RecordTripTabPageViewModel(
            new FakeNavigationService(),
            new FakePopupNavigationService(),
            new FakeLocationService(),
            new FakePermissions(),
            new FakeMainThread(),
            new FakeDispatcher(),
            repository,
            new FakeGpsDataStorageService(),
            new FakeRecordingRemoteControls(),
            settings,
            Tutorials.Create());

        viewModel.SelectedTripType = first;
        viewModel.SelectedTripType = null;
        repository.CompleteLoad();

        await WaitUntilAsync(() => viewModel.TripTypes.Count == 2);

        Assert.Null(viewModel.SelectedTripType);
        Assert.Equal(string.Empty, settings.LastTripTypeId);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (int attempt = 0; attempt < 500 && !condition(); attempt++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.True(condition(), "Der asynchrone Ladevorgang wurde nicht rechtzeitig abgeschlossen.");
    }

    /// <summary>
    /// iOS can end background updates without any error. The watchdog maps the platform snapshot to
    /// a visible warning so a silently stopped recording is no longer invisible.
    /// </summary>
    [Fact]
    public void DescribeCaptureProblem_ReportsAStoppedCapture()
    {
        var stopped = LocationCaptureHealth.Tracked(false, "Immer", 919, DateTimeOffset.Now, 1.2);

        Assert.NotNull(RecordTripTabPageViewModel.DescribeCaptureProblem(stopped));
    }

    [Fact]
    public void DescribeCaptureProblem_ReportsAFixGapLongerThanTheTolerance()
    {
        var silent = LocationCaptureHealth.Tracked(true, "Immer", 919, DateTimeOffset.Now.AddSeconds(-90), 90);

        Assert.NotNull(RecordTripTabPageViewModel.DescribeCaptureProblem(silent));
    }

    [Fact]
    public void DescribeCaptureProblem_StaysQuiet_ForAHealthyCaptureAndForUntrackedPlatforms()
    {
        var healthy = LocationCaptureHealth.Tracked(true, "Immer", 42, DateTimeOffset.Now, 1.2);

        Assert.Null(RecordTripTabPageViewModel.DescribeCaptureProblem(healthy));

        // Android and desktop report no capture details; "unbekannt" is not "gestoppt".
        Assert.Null(RecordTripTabPageViewModel.DescribeCaptureProblem(LocationCaptureHealth.Unknown));
    }

    [Fact]
    public void SelectedTripType_UpdatesStorageContextAndFloatsTheTypeToTheFavoritesFront()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var third = NewTripType("C");
        var fixture = new Fixture(repository => repository.Seed(first, second, third));

        // The full list keeps its stable usage order; the quick-pick chips mirror its front.
        Assert.Equal(new[] { first.ID, second.ID, third.ID }, fixture.ViewModel.TripTypes.Select(t => t.ID));
        Assert.Equal(new[] { first.ID, second.ID, third.ID }, fixture.ViewModel.FavoriteTripTypes.Select(t => t.ID));

        fixture.ViewModel.SelectedTripType = third;

        Assert.Equal(third.ID, fixture.Gps.CurrentTripTypeId);
        Assert.Equal(third.ID.ToString(), fixture.RecordingSettings.LastTripTypeId);
        Assert.Equal(third.ID, fixture.ViewModel.Context.TripType?.ID);
        Assert.Equal("C", fixture.ViewModel.SelectedTripTypeName);
        Assert.Equal(new[] { third.ID, first.ID, second.ID }, fixture.ViewModel.FavoriteTripTypes.Select(t => t.ID));

        // Reordering the chips must not disturb the stable full list.
        Assert.Equal(new[] { first.ID, second.ID, third.ID }, fixture.ViewModel.TripTypes.Select(t => t.ID));

        fixture.ViewModel.SelectedTripType = null;

        Assert.Null(fixture.Gps.CurrentTripTypeId);
        Assert.Null(fixture.ViewModel.Context.TripType);
        Assert.Equal(string.Empty, fixture.RecordingSettings.LastTripTypeId);
        Assert.Equal("Aktivität wählen", fixture.ViewModel.SelectedTripTypeName);
    }

    [Fact]
    public void SelectedTripType_NotInTheFavorites_IsInsertedAtTheFrontAndTrimsTheRest()
    {
        var types = new[] { NewTripType("A"), NewTripType("B"), NewTripType("C"), NewTripType("D"), NewTripType("E") };
        var fixture = new Fixture(repository => repository.Seed(types));

        Assert.Equal(types.Take(4).Select(t => t.ID), fixture.ViewModel.FavoriteTripTypes.Select(t => t.ID));

        fixture.ViewModel.SelectedTripType = types[4];

        Assert.Equal(
            new[] { types[4].ID, types[0].ID, types[1].ID, types[2].ID },
            fixture.ViewModel.FavoriteTripTypes.Select(t => t.ID));
    }

    [Fact]
    public void SelectedTripType_IsRememberedInTheQuickPickHistory_AcrossPageInstances()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var third = NewTripType("C");
        var settings = new FakeRecordingSettings();

        var firstPage = new Fixture(repository => repository.Seed(first, second, third), settings);
        firstPage.ViewModel.SelectedTripType = third;
        firstPage.ViewModel.SelectedTripType = second;

        // The picks, not the recorded trips, define the history.
        Assert.Equal(new[] { second.ID, third.ID, first.ID }, settings.RecentTripTypeIds);

        // A fresh page (i.e. the next app start) opens with the stored order instead of the usage order.
        var nextPage = new Fixture(repository => repository.Seed(first, second, third), settings);

        Assert.Equal(
            new[] { second.ID, third.ID, first.ID },
            nextPage.ViewModel.FavoriteTripTypes.Select(chip => chip.ID));
    }

    [Fact]
    public void QuickPick_KeepsATypeThatWasPickedButNeverRecorded()
    {
        var run = NewTripType("A");
        var walk = NewTripType("B");
        var settings = new FakeRecordingSettings();

        // No trips at all: the type exists only in the picked history.
        var firstPage = new Fixture(repository => repository.Seed(run, walk), settings);
        firstPage.ViewModel.SelectedTripType = walk;

        var nextPage = new Fixture(repository => repository.Seed(run, walk), settings);

        Assert.Equal(new[] { walk.ID, run.ID }, nextPage.ViewModel.FavoriteTripTypes.Select(chip => chip.ID));
        Assert.Equal(walk.ID, nextPage.ViewModel.SelectedTripType?.ID);
    }

    [Fact]
    public void QuickPick_MarksOnlyTheActiveTypeAsSelected()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var fixture = new Fixture(repository => repository.Seed(first, second));

        fixture.ViewModel.SelectedTripType = second;

        // The active chip floats to the front and is the only highlighted one.
        Assert.Equal(
            new[] { true, false },
            fixture.ViewModel.FavoriteTripTypes.Select(chip => chip.IsSelected));

        fixture.ViewModel.SelectedTripType = null;

        Assert.All(fixture.ViewModel.FavoriteTripTypes, chip => Assert.False(chip.IsSelected));
    }

    [Fact]
    public void SelectedTripType_IsRestoredAndSavedForTheNextRecordingPage()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var firstPage = new Fixture(repository => repository.Seed(first, second));

        firstPage.ViewModel.SelectedTripType = second;

        var secondPage = new Fixture(
            repository => repository.Seed(first, second),
            firstPage.RecordingSettings);

        Assert.Equal(second.ID, secondPage.ViewModel.SelectedTripType?.ID);
        Assert.Equal(second.ID, secondPage.Gps.CurrentTripTypeId);
        Assert.Empty(secondPage.Gps.AppliedTripTypeIds);
    }

    [Fact]
    public void Constructor_RestoringAType_DoesNotApplyItToAnOpenRecording()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var settings = new FakeRecordingSettings { LastTripTypeId = second.ID.ToString() };

        var fixture = new Fixture(repository => repository.Seed(first, second), settings);
        fixture.Gps.AppliedTripTypeIds.Clear();

        fixture.ViewModel.SelectedTripType = first;

        Assert.Equal(new Guid?[] { first.ID }, fixture.Gps.AppliedTripTypeIds);
    }

    [Fact]
    public void Constructor_DeletedSavedType_FallsBackToTheFirstAvailableType()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var settings = new FakeRecordingSettings { LastTripTypeId = Guid.NewGuid().ToString() };

        var fixture = new Fixture(repository => repository.Seed(first, second), settings);

        Assert.Equal(first.ID, fixture.ViewModel.SelectedTripType?.ID);
    }

    /// <summary>
    /// Regression test for the reported bug: the activity is not only a setting for the next trip. Once
    /// the recording is running the trip row already exists (it is written with the first GPS fix), so
    /// the change has to be handed to the storage service - which owns that row - instead of only being
    /// stored for the next trip. Otherwise the finished trip kept the old type in the overview until it
    /// was edited manually.
    /// </summary>
    [Fact]
    public async Task SelectedTripType_WhileRecording_IsAppliedToTheRunningTrip()
    {
        var first = NewTripType("A");
        var second = NewTripType("B");
        var fixture = new Fixture(repository => repository.Seed(first, second));
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.True(fixture.ViewModel.IsRecording);

        fixture.ViewModel.SelectedTripType = second;

        Assert.Equal(second.ID, fixture.Gps.CurrentTripTypeId);
        Assert.Equal(second.ID, fixture.Gps.AppliedTripTypeIds[^1]);
        Assert.Equal(second.ID, fixture.ViewModel.Context.TripType?.ID);
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(59_999, "00:59")]
    [InlineData(61_000, "01:01")]
    [InlineData(3_599_000, "59:59")]
    [InlineData(3_600_000, "1:00:00")]
    [InlineData(7_323_000, "2:02:03")]
    public void FormatElapsed_UsesCompactMinutesAndExpandsPastOneHour(double milliseconds, string expected)
    {
        Assert.Equal(expected, RecordTripTabPageViewModel.FormatElapsed(TimeSpan.FromMilliseconds(milliseconds)));
    }

    /// <summary>
    /// <c>LoadTripTypesAsync</c> runs fire-and-forget from the constructor. Because the fakes complete
    /// synchronously the await continues inline, so the list is ready before the constructor returns —
    /// no polling needed.
    /// </summary>
    [Fact]
    public void Constructor_LoadsTripTypesSynchronously()
    {
        var fixture = new Fixture(repository => repository.Seed(NewTripType("A"), NewTripType("B")));

        Assert.Equal(2, fixture.ViewModel.TripTypes.Count);
    }

    [Fact]
    public void Constructor_OrdersTripTypesByLastUseThenByUsageCount()
    {
        var now = DateTimeOffset.UtcNow;
        var recent = NewTripType("Zuletzt benutzt");
        var frequent = NewTripType("Haeufig, aber alt");
        var rare = NewTripType("Selten, genauso alt");
        var unused = NewTripType("Nie benutzt");

        var fixture = new Fixture(repository =>
        {
            repository.Seed(recent, frequent, rare, unused);
            repository.Seed(
                NewTrip(now, recent.ID),
                NewTrip(now.AddDays(-10), frequent.ID),
                NewTrip(now.AddDays(-11), frequent.ID),
                NewTrip(now.AddDays(-12), frequent.ID),
                NewTrip(now.AddDays(-13), frequent.ID),
                NewTrip(now.AddDays(-14), frequent.ID),
                NewTrip(now.AddDays(-10), rare.ID));
        });

        Assert.Equal(
            new[] { recent.ID, frequent.ID, rare.ID, unused.ID },
            fixture.ViewModel.TripTypes.Select(t => t.ID));

        // The most recently used type is preselected.
        Assert.Equal(recent.ID, fixture.ViewModel.SelectedTripType?.ID);
    }

    [Fact]
    public async Task CanStop_IsOnlyTrueWhileATripIsOpen()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        Assert.False(fixture.ViewModel.CanStop);

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.True(fixture.ViewModel.CanStop);

        // A paused trip is still open and must stay stoppable.
        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.True(fixture.ViewModel.IsPaused);
        Assert.True(fixture.ViewModel.CanStop);

        await fixture.ViewModel.StopListeningCommand.ExecuteAsync(null);
        Assert.False(fixture.ViewModel.CanStop);
    }

    [Fact]
    public async Task IsRecording_TogglesTripTypeSelectionAndRaisesPropertyChanged()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        Assert.True(fixture.ViewModel.IsTripTypeSelectionVisible);

        var changed = new List<string?>();
        fixture.ViewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);

        Assert.False(fixture.ViewModel.IsTripTypeSelectionVisible);
        Assert.Contains(nameof(RecordTripTabPageViewModel.IsTripTypeSelectionVisible), changed);
        Assert.Contains(nameof(RecordTripTabPageViewModel.IsRecording), changed);
    }

    /// <summary>
    /// Starting and pausing have to be told to the platform, otherwise the lock screen would keep
    /// offering "Pausieren" for a recording that is already paused (and the other way round).
    /// </summary>
    [Fact]
    public async Task StartAndPause_PublishTheStateToTheLockScreen()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.Equal(RecordingRemoteState.Recording, fixture.Remote.LastState);

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.Equal(RecordingRemoteState.Paused, fixture.Remote.LastState);

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        Assert.Equal(RecordingRemoteState.Recording, fixture.Remote.LastState);

        await fixture.ViewModel.StopListeningCommand.ExecuteAsync(null);
        Assert.Equal(RecordingRemoteState.Stopped, fixture.Remote.LastState);
    }

    /// <summary>A tap on the lock screen's "Pausieren" button is the button on the page.</summary>
    [Fact]
    public async Task RemotePause_SuspendsTheRecording()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        fixture.Dispatcher.RaiseTimerTick();

        var beforePause = ParseElapsed(fixture.ViewModel.StopWatchTime);

        fixture.Remote.TapPause();

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.True(fixture.ViewModel.IsPaused);
        Assert.Equal("Pausiert", fixture.ViewModel.StatusText);
        Assert.Equal(PlayIcon, fixture.ViewModel.RecordIconSourceString);
        Assert.Equal(1, fixture.Location.PauseListeningCalls);

        // The pause reports its own elapsed time (the stopwatch reading, slightly ahead of the
        // rounded label), which is what the lock screen keeps showing.
        Assert.True(
            fixture.Remote.Updates[^1].Elapsed >= beforePause,
            $"Sperrbildschirm-Zeit {fixture.Remote.Updates[^1].Elapsed} < {beforePause}.");
    }

    [Fact]
    public async Task RemoteResume_ContinuesThePausedRecordingWithItsElapsedTime()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        fixture.Dispatcher.RaiseTimerTick();
        var beforePause = ParseElapsed(fixture.ViewModel.StopWatchTime);

        fixture.Remote.TapPause();
        await Task.Delay(60, TestContext.Current.CancellationToken);
        fixture.Remote.TapResume();
        fixture.Dispatcher.RaiseTimerTick();

        Assert.True(fixture.ViewModel.IsRecording);
        Assert.False(fixture.ViewModel.IsPaused);
        Assert.Equal(2, fixture.Location.StartListeningCalls);
        Assert.True(ParseElapsed(fixture.ViewModel.StopWatchTime) >= beforePause);
    }

    /// <summary>A stop from the lock screen ends the trip and clears the clock like the page does.</summary>
    [Fact]
    public async Task RemoteStop_FinalizesTheTripAndResetsTheClock()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        await Task.Delay(60, TestContext.Current.CancellationToken);
        fixture.Dispatcher.RaiseTimerTick();

        fixture.Remote.TapStop();

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.False(fixture.ViewModel.IsPaused);
        Assert.Equal("Bereit", fixture.ViewModel.StatusText);
        Assert.Equal("00:00", fixture.ViewModel.StopWatchTime);
        Assert.Equal(1, fixture.Location.StopListeningAndDrainCalls);
        Assert.Equal(1, fixture.Gps.FinalizeTripCalls);
    }

    /// <summary>Stopping a paused recording from the lock screen is the only way out of a pause away from the app.</summary>
    [Fact]
    public async Task RemoteStop_WhilePaused_FinalizesTheTrip()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        await fixture.ViewModel.StartListeningCommand.ExecuteAsync(null);
        fixture.Remote.TapPause();
        fixture.Remote.TapStop();

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.False(fixture.ViewModel.IsPaused);
        Assert.Equal(1, fixture.Gps.FinalizeTripCalls);
    }

    /// <summary>
    /// Buttons can arrive when they no longer fit: a second tap, or a notification that was still on
    /// screen when the recording started somewhere else. They must not start or stop the wrong thing.
    /// </summary>
    [Fact]
    public void RemoteCommands_WithoutMatchingState_DoNothing()
    {
        var fixture = new Fixture();
        fixture.Permissions.Status = PermissionStatus.Granted;

        fixture.Remote.TapPause();
        fixture.Remote.TapResume();
        fixture.Remote.TapStop();

        Assert.False(fixture.ViewModel.IsRecording);
        Assert.False(fixture.ViewModel.IsPaused);
        Assert.Equal("Bereit", fixture.ViewModel.StatusText);
        Assert.Equal(0, fixture.Location.StartListeningCalls);
        Assert.Equal(0, fixture.Location.PauseListeningCalls);
        Assert.Equal(0, fixture.Location.StopListeningAndDrainCalls);
        Assert.Empty(fixture.Remote.Updates);
    }
}
