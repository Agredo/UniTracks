using System.Linq.Expressions;
using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.IO;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using UniTracks.Data.Repository;
using UniTracks.Models.GPS;
using UniTracks.Services.ApplicationModel;
using UniTracks.Services.ApplicationModel.Permissions;
using UniTracks.Services.Data;
using UniTracks.Services.Dispatching;
using UniTracks.Services.Location;
using UniTracks.Services.Sync;
using UniTracks.ViewModels.Guidance;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.Tests.ViewModels.Fakes;

/// <summary>
/// Hand-written fakes for the ViewModel layer. <c>UniTracks.ViewModels</c> depends on nothing but
/// interfaces (it has no MAUI reference at all), so plain fakes are enough and no mocking library is
/// needed.
///
/// Deliberate design rule: every <see cref="Task"/>-returning member completes <em>synchronously</em>
/// (via <see cref="Task.FromResult{TResult}"/> / <see cref="Task.CompletedTask"/>). Both ViewModels
/// start work from their constructor with a fire-and-forget <c>_ = SomethingAsync()</c>; because an
/// <c>await</c> over an already-completed task continues inline, that work has already finished by
/// the time the constructor returns. That makes the constructor side effects deterministic instead
/// of racy. Returning <c>Task.Run(...)</c> here would silently break that.
/// </summary>
internal sealed class FakeNavigationService : INavigationService
{
    public Dictionary<string, object> Parameters { get; set; } = new();

    public int NavigateBackCalls { get; private set; }

    public List<(string Route, bool Animate, IDictionary<string, object>? Parameters)> Navigations { get; } = new();

    public Task NavigateBack()
    {
        NavigateBackCalls++;
        return Task.CompletedTask;
    }

    public Task ShellNavigationTo(string route) => Record(route, false, null);

    public Task ShellNavigationTo(string route, bool animate) => Record(route, animate, null);

    public Task ShellNavigationTo(string route, Dictionary<string, object> parameters) =>
        Record(route, false, parameters);

    public Task ShellNavigationTo(string route, bool animate, IDictionary<string, object> parameters) =>
        Record(route, animate, parameters);

    private Task Record(string route, bool animate, IDictionary<string, object>? parameters)
    {
        Navigations.Add((route, animate, parameters));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Popup fake. Popup results default to <c>default(T)</c> — i.e. "user dismissed the popup" — which
/// is the safe outcome for the ViewModels under test: <c>SearchTripType</c> only acts on a non-null
/// selection.
/// </summary>
internal sealed class FakePopupNavigationService : IPopupNavigationService
{
    public IDictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

    public string EditDocumentLabelPopup { get; set; } = string.Empty;

    public List<string> ShownPopups { get; } = new();

    /// <summary>When set, the next <c>ShowPopupAsync</c> throws it, modelling a popup that could not be presented.</summary>
    public Exception? ShowFailure { get; set; }

    public void ShowPopup(string popupName) => ShownPopups.Add(popupName);

    public void ShowPopup(string popupName, Dictionary<string, object> parameters) => ShownPopups.Add(popupName);

    public Task<TResult> ShowPopupByViewModel<TViewModel, TResult>(string titel, string description)
        where TViewModel : BasePopupViewModel
        where TResult : new()
    {
        ShownPopups.Add(typeof(TViewModel).Name);
        return Task.FromResult(default(TResult)!);
    }

    public Task<T> ShowPopup<T>(string popupName)
    {
        ShownPopups.Add(popupName);
        return Task.FromResult(default(T)!);
    }

    public Task<T> ShowPopup<T>(string popupName, Dictionary<string, object> parameters)
    {
        ShownPopups.Add(popupName);
        return Task.FromResult(default(T)!);
    }

    public Task ShowPopupAsync<TViewModel>(CancellationToken cancellationToken = default)
        where TViewModel : class
    {
        if (ShowFailure is not null)
        {
            throw ShowFailure;
        }

        ShownPopups.Add(typeof(TViewModel).Name);
        return Task.CompletedTask;
    }

    public Task<TResult?> ShowPopupAsync<TViewModel, TResult>(CancellationToken cancellationToken = default)
        where TViewModel : class
    {
        ShownPopups.Add(typeof(TViewModel).Name);
        return Task.FromResult(default(TResult));
    }

    public Task<TResult?> ShowPopupAsync<TViewModel, TResult>(
        Action<TViewModel> onViewModelCreated,
        CancellationToken cancellationToken = default)
        where TViewModel : class
    {
        ShownPopups.Add(typeof(TViewModel).Name);
        return Task.FromResult(default(TResult));
    }

    public Task<TResult?> ShowPopupAsync<TViewModel, TResult>(
        Func<TViewModel, Task> onViewModelCreated,
        CancellationToken cancellationToken = default)
        where TViewModel : class
    {
        ShownPopups.Add(typeof(TViewModel).Name);
        return Task.FromResult(default(TResult));
    }
}

/// <summary>Counts how often the notes were shown, so the settings button can be checked.</summary>
internal sealed class FakeWhatsNewPresenter : IWhatsNewPresenter
{
    public int Shown { get; private set; }

    public Task<bool> ShowIfNewAsync() => Task.FromResult(false);

    public Task ShowAsync()
    {
        Shown++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeWelcomeService : IWelcomeService
{
    public int ToursShown { get; private set; }

    public Task ShowIfDueAsync() => Task.CompletedTask;

    public Task ShowTourAgainAsync()
    {
        ToursShown++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeDeletedTrips : IDeletedTrips
{
    public List<Guid> Ids { get; } = [];

    public Task<IReadOnlyList<Guid>> GetAllAsync() => Task.FromResult<IReadOnlyList<Guid>>([.. Ids]);

    public Task AddAsync(Guid tripId)
    {
        Ids.Add(tripId);
        return Task.CompletedTask;
    }
}

/// <summary>The real engine with the real plan, so a test sees what the user would see.</summary>
internal static class Tutorials
{
    public static TutorialEngine Create(out TutorialState state)
    {
        var store = new MemoryTutorialStore();
        state = store.Load();
        return new TutorialEngine(UniTracksTutorials.Create(), store, TimeProvider.System);
    }

    public static TutorialEngine Create() => Create(out _);
}

internal sealed class FakeLocationService : ILocationService
{
    public int StartListeningCalls { get; private set; }

    public int StopListeningCalls { get; private set; }

    /// <summary>Full stops, which wait for platform drain delivery before returning.</summary>
    public int StopListeningAndDrainCalls { get; private set; }

    /// <summary>Suspensions that keep the platform session (and the trip) alive.</summary>
    public int PauseListeningCalls { get; private set; }

    /// <summary>What <see cref="Health"/> reports; tests set this to drive the capture watchdog.</summary>
    public LocationCaptureHealth Health { get; set; } = LocationCaptureHealth.Unknown;

    public Action<GPSInformatoion>? LastCallback { get; private set; }

    public Task StartListening(Action<GPSInformatoion> onLocationReceived)
    {
        StartListeningCalls++;
        LastCallback = onLocationReceived;
        return Task.CompletedTask;
    }

    public Task StartListening()
    {
        StartListeningCalls++;
        return Task.CompletedTask;
    }

    public void StopListening() => StopListeningCalls++;

    public void PauseListening() => PauseListeningCalls++;

    public Task StopListeningAndDrainAsync()
    {
        StopListeningAndDrainCalls++;
        return Task.CompletedTask;
    }
}

/// <summary>
/// Lock-screen fake: records what the ViewModel publishes to the platform, and lets a test raise a
/// button tap the way the platform would (from another thread, while the page is off screen).
/// </summary>
internal sealed class FakeRecordingRemoteControls : IRecordingRemoteControls
{
    public event EventHandler? PauseRequested;

    public event EventHandler? ResumeRequested;

    public event EventHandler? StopRequested;

    public List<(RecordingRemoteState State, TimeSpan Elapsed)> Updates { get; } = new();

    public RecordingRemoteState? LastState => Updates.Count == 0 ? null : Updates[^1].State;

    public void Update(RecordingRemoteState state, TimeSpan elapsed) => Updates.Add((state, elapsed));

    public void TapPause() => PauseRequested?.Invoke(this, EventArgs.Empty);

    public void TapResume() => ResumeRequested?.Invoke(this, EventArgs.Empty);

    public void TapStop() => StopRequested?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// Permission fake. <see cref="Status"/> is returned for both the status check and the request, so a
/// single assignment models "user denies" or "user grants".
/// </summary>
internal sealed class FakePermissions : IPermissions
{
    public PermissionStatus Status { get; set; } = PermissionStatus.Granted;

    /// <summary>Returned by <see cref="RequestPermissionAsync"/> instead of <see cref="Status"/> when set.</summary>
    public PermissionStatus? StatusAfterRequest { get; set; }

    public bool ShouldShowRationaleResult { get; set; }

    public List<Permission> CheckedPermissions { get; } = new();

    public List<Permission> RequestedPermissions { get; } = new();

    public Task<PermissionStatus> CheckPermissionStatusAsync(Permission permission)
    {
        CheckedPermissions.Add(permission);
        return Task.FromResult(Status);
    }

    public Task<PermissionStatus> RequestPermissionAsync(Permission permission)
    {
        RequestedPermissions.Add(permission);
        return Task.FromResult(StatusAfterRequest ?? Status);
    }

    public bool ShouldShowRationale(Permission permission) => ShouldShowRationaleResult;
}

/// <summary>Records whether the app's system settings page was opened.</summary>
internal sealed class FakeAppSettings : IAppSettings
{
    public bool WasShown { get; private set; }

    public Task<bool> ShowAsync()
    {
        WasShown = true;
        return Task.FromResult(true);
    }
}

/// <summary>Runs everything inline: the ViewModels only use the main thread to update bound text.</summary>
internal sealed class FakeMainThread : IMainThread
{
    public bool IsMainThread => true;

    public void BeginInvokeOnMainThread(Action action) => action();

    public Task InvokeOnMainThreadAsync(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    public Task<T> InvokeOnMainThreadAsync<T>(Func<T> func) => Task.FromResult(func());
}

/// <summary>
/// Timer fake. The real platform timer ticks on a background thread and the ViewModel's handler then
/// pushes the stopwatch reading to the UI; <see cref="RaiseTimerTick"/> reproduces exactly that, which
/// is the only way to observe the clock without sleeping on a real timer.
/// </summary>
internal sealed class FakeDispatcher : IDispatcher
{
    public int CreateTimerCalls { get; private set; }

    public TimeSpan? TimerInterval { get; private set; }

    public int StartTimerCalls { get; private set; }

    public int StopTimerCalls { get; private set; }

    public EventHandler? TickHandler { get; private set; }

    public void CreateTimer(TimeSpan interval)
    {
        CreateTimerCalls++;
        TimerInterval = interval;
    }

    public void AddEventHandler(EventHandler handler) => TickHandler = handler;

    public void RemoveEventHandler(EventHandler handler)
    {
        if (ReferenceEquals(TickHandler, handler))
        {
            TickHandler = null;
        }
    }

    public void AddEventHandlerInMainThread(EventHandler handler) => TickHandler = handler;

    public void RemoveAllEventHandlers() => TickHandler = null;

    public void StopTimer() => StopTimerCalls++;

    public void StartTimer() => StartTimerCalls++;

    /// <summary>Fires the captured timer callback, as the platform timer would.</summary>
    public void RaiseTimerTick() => TickHandler?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// File-system stub. The ViewModels under test only forward the app data directory, so every member
/// that would touch a real file returns an empty result instead.
/// </summary>
internal sealed class FakeFileSystem : IFileSystem
{
    public string AppDataDirectory { get; set; } = "test://app-data";

    /// <summary>Answer of <see cref="PickFilePath"/>; set to mimic a file the user picked.</summary>
    public string PickFilePathResult { get; set; } = string.Empty;

    public List<(string Title, IReadOnlyList<string> Files)> SharedFiles { get; } = new();

    public Task<string> PickFilePath() => Task.FromResult(PickFilePathResult);

    public Task<string> PickDirectoryPath() => Task.FromResult(string.Empty);

    public Task<string> CopyFolderToAppDirectory(string source, string destination) => Task.FromResult(string.Empty);

    public Task<bool> StoreFile(byte[] content, string fileName, string folder) => Task.FromResult(true);

    public Task<string> EnsureAppPackageFileCopiedAsync(string fileName, string destination) =>
        Task.FromResult(string.Empty);

    public Task<string?> ReadAppPackageFileAsync(string fileName) => Task.FromResult<string?>(string.Empty);

    public Task ShareFileAsync(string fileName, string title) => Task.CompletedTask;

    public Task ShareFilesAsync(string title, IEnumerable<string> fileNames)
    {
        SharedFiles.Add((title, fileNames.ToList()));
        return Task.CompletedTask;
    }

    public Task SaveFileAsync(string fileName) => Task.CompletedTask;

    public Task SaveFilesAsync(IEnumerable<string> fileNames) => Task.CompletedTask;
}

/// <summary>
/// Stub for the "save under" dialog. It records every request and answers with
/// <see cref="Result"/>, which defaults to a successful save.
/// </summary>
internal sealed class FakeFileExportService : IFileExportService
{
    public List<(string SourcePath, string SuggestedFileName)> Requests { get; } = new();

    public FileExportResult Result { get; set; } = FileExportResult.Saved("test://saved.db");

    public Task<FileExportResult> SaveCopyAsync(
        string sourcePath,
        string suggestedFileName,
        CancellationToken cancellationToken = default)
    {
        Requests.Add((sourcePath, suggestedFileName));
        return Task.FromResult(Result);
    }
}

/// <summary>Persistent recording preference used by the type-selection tests.</summary>
internal sealed class FakeRecordingSettings : UniTracks.Services.Settings.IRecordingSettings
{
    public string LastTripTypeId { get; set; } = string.Empty;

    /// <summary>The persisted history, as the real settings store would hand it back.</summary>
    public IReadOnlyList<Guid> RecentTripTypeIds { get; set; } = Array.Empty<Guid>();
}

internal sealed class FakeGpsDataStorageService : IGpsDataStorageService
{
    public Guid? CurrentTripTypeId { get; set; }

    /// <summary>Trip type ids passed to <see cref="IGpsDataStorageService.ApplyTripTypeAsync"/>, in call order.</summary>
    public List<Guid?> AppliedTripTypeIds { get; } = new();

    public int FinalizeTripCalls { get; private set; }

    /// <summary>Set to true to mimic a recording that is still open, so a stop has a trip to finalise.</summary>
    public bool IsTripInProgress { get; set; } = true;

    public List<GPSInformatoion> StoredData { get; } = new();

    public List<LocationModel> Locations { get; } = new();

    public Task StoreData(GPSInformatoion information, Action<GPSInformatoion> callback)
    {
        StoredData.Add(information);
        callback(information);
        return Task.CompletedTask;
    }

    public Task StoreData(GPSInformatoion information)
    {
        StoredData.Add(information);
        return Task.CompletedTask;
    }

    public Task<List<LocationModel>> getAll() => Task.FromResult(Locations.ToList());

    public Task ApplyTripTypeAsync(Guid? tripTypeId)
    {
        CurrentTripTypeId = tripTypeId;
        AppliedTripTypeIds.Add(tripTypeId);
        return Task.CompletedTask;
    }

    public void FinalizeTrip() => FinalizeTripCalls++;
}

/// <summary>
/// In-memory <see cref="IRepository"/>. Tables are keyed by entity type, so the same instance serves
/// the <c>User</c>, <c>TripType</c>, <c>Trip</c> and <c>Location</c> queries a ViewModel issues.
///
/// Two details matter for the tests: writes mutate the seeded instances in place (the ViewModels
/// assert on the very objects they were handed), and every write is appended to
/// <see cref="Calls"/> so call <em>order</em> can be asserted — that is what pins down finding #7,
/// where locations have to be deleted before their trip.
/// </summary>
internal sealed class InMemoryRepository : IRepository
{
    private readonly Dictionary<Type, List<object>> tables = new();
    private long dataVersion;

    public string DatabasePath => "test://unitracks-in-memory";

    /// <inheritdoc />
    public long DataVersion => dataVersion;

    public List<(string Operation, Type EntityType, IReadOnlyList<object> Entities)> Calls { get; } = new();

    /// <summary>
    /// Every read in call order, with the includes the caller asked for. The includes are what the
    /// trip list is judged on: pulling the GPS points of every trip into the list was what made that
    /// tab slow, and the tests keep it from creeping back in.
    /// </summary>
    public List<(Type EntityType, IReadOnlyList<string> Includes)> Reads { get; } = new();

    /// <summary>Replaces the table for <typeparamref name="TEntity"/> with <paramref name="entities"/>.</summary>
    public void Seed<TEntity>(params TEntity[] entities)
        where TEntity : class
    {
        var table = Table<TEntity>();
        table.Clear();
        table.AddRange(entities.Cast<object>());
    }

    public IReadOnlyList<TEntity> Rows<TEntity>() => Table<TEntity>().Cast<TEntity>().ToList();

    public Task<TEntity> Add<TEntity>(TEntity entity)
        where TEntity : class
    {
        Calls.Add(("Add", typeof(TEntity), new object[] { entity! }));
        dataVersion++;
        Table<TEntity>().Add(entity!);
        return Task.FromResult(entity);
    }

    public Task<TEntity> Update<TEntity>(TEntity entity)
        where TEntity : class
    {
        Calls.Add(("Update", typeof(TEntity), new object[] { entity! }));
        dataVersion++;
        return Task.FromResult(entity);
    }

    public Task Delete<TEntity>(TEntity entity)
        where TEntity : class
    {
        dataVersion++;
        Calls.Add(("Delete", typeof(TEntity), new object[] { entity! }));
        Table<TEntity>().Remove(entity!);
        return Task.CompletedTask;
    }

    public Task DeleteRange<TEntity>(IEnumerable<TEntity> entities)
        where TEntity : class
    {
        var deleted = entities.Cast<object>().ToList();
        dataVersion++;
        Calls.Add(("DeleteRange", typeof(TEntity), deleted));

        foreach (var entity in deleted)
        {
            Table<TEntity>().Remove(entity);
        }

        return Task.CompletedTask;
    }

    public Task<TEntity?> GetByIdAsync<TEntity>(Guid id)
        where TEntity : class =>
        throw new NotSupportedException("Kein ViewModel unter Test liest per ID; bitte bei Bedarf ergaenzen.");

    /// <summary>
    /// Includes are ignored: the fake stores whole object graphs, so a seeded <c>Trip</c> already
    /// carries its <c>Locations</c> the way the real include would materialise them.
    /// </summary>
    public Task<IEnumerable<TEntity>> GetAllAsync<TEntity>(params Expression<Func<TEntity, object>>[] includes)
        where TEntity : class
    {
        Reads.Add((typeof(TEntity), IncludeNames(includes)));
        return Task.FromResult<IEnumerable<TEntity>>(Table<TEntity>().Cast<TEntity>().ToList());
    }

    public Task<IEnumerable<TEntity>> GetAsync<TEntity>(
        Expression<Func<TEntity, bool>>? filter = null,
        params Expression<Func<TEntity, object>>[] includes)
        where TEntity : class =>
        Task.FromResult(Get(filter, includes));

    public IEnumerable<TEntity> Get<TEntity>(
        Expression<Func<TEntity, bool>>? filter = null,
        params Expression<Func<TEntity, object>>[] includes)
        where TEntity : class
    {
        Reads.Add((typeof(TEntity), IncludeNames(includes)));

        var rows = Table<TEntity>().Cast<TEntity>();
        return filter is null ? rows.ToList() : rows.Where(filter.Compile()).ToList();
    }

    private static IReadOnlyList<string> IncludeNames(IEnumerable<LambdaExpression> includes) =>
        includes.Select(include => include.ToString()).ToList();

    private List<object> Table<TEntity>()
    {
        if (!tables.TryGetValue(typeof(TEntity), out var table))
        {
            table = new List<object>();
            tables[typeof(TEntity)] = table;
        }

        return table;
    }
}

/// <summary>
/// Settings fake that keeps the value in memory, so a test can assert what the ViewModel wrote.
/// </summary>
internal sealed class FakeTrackSmoothingSettings : UniTracks.Services.Settings.ITrackSmoothingSettings
{
    public bool IsEnabled { get; set; } = true;
}

/// <summary>Trip card layout fake, mirroring <see cref="FakeTrackSmoothingSettings"/>.</summary>
internal sealed class FakeTripCardLayoutSettings : UniTracks.Services.Settings.ITripCardLayoutSettings
{
    public bool IsCompact { get; set; }
}

/// <summary>
/// In-memory stand-in for the persisted trip filter. The strings are the same ones the real
/// preferences store, so a test can seed a filter exactly as a previous run left it.
/// </summary>
internal sealed class FakeTripFilterSettings : UniTracks.Services.Settings.ITripFilterSettings
{
    public string TypeIds { get; set; } = string.Empty;

    public string DateRange { get; set; } = "All";

    public string Durations { get; set; } = string.Empty;

    public string Distances { get; set; } = string.Empty;
}

/// <summary>Static trip type catalogue; the edit popup resolves the trip's current type through it.</summary>
internal sealed class FakeTripTypeCatalog : UniTracks.Services.Comparison.ITripTypeCatalog
{
    private readonly Dictionary<Guid, UniTracks.Models.Trip.TripType> types;

    public FakeTripTypeCatalog(params UniTracks.Models.Trip.TripType[] types) =>
        this.types = types.ToDictionary(type => type.ID);

    public Task<IReadOnlyDictionary<Guid, UniTracks.Models.Trip.TripType>> GetAllAsync() =>
        Task.FromResult<IReadOnlyDictionary<Guid, UniTracks.Models.Trip.TripType>>(types);

    public Task<UniTracks.Models.Trip.TripType?> GetAsync(Guid? tripTypeId) =>
        Task.FromResult(tripTypeId is Guid id && types.TryGetValue(id, out var type) ? type : null);
}

/// <summary>Map style fake, mirroring <see cref="FakeTrackSmoothingSettings"/>.</summary>
internal sealed class FakeMapStyleSettings : UniTracks.Services.Settings.IMapStyleSettings
{
    public UniTracks.Services.Settings.MapStyleKind Style { get; set; } =
        UniTracks.Services.Settings.MapStyleCatalog.Default;
}

/// <summary>
/// Statistics fake: returns the seeded snapshot and records how many weekly buckets were asked for,
/// so the profile hero can be tested without building real trips.
/// </summary>
internal sealed class FakeStatisticsService : UniTracks.Services.Stats.IStatisticsService
{
    public UniTracks.Services.Stats.StatisticsSnapshot Snapshot { get; set; } = new();

    public int? RequestedWeekCount { get; private set; }

    public Task<UniTracks.Services.Stats.StatisticsSnapshot> GetSnapshotAsync(int weekCount = 8)
    {
        RequestedWeekCount = weekCount;
        return Task.FromResult(Snapshot);
    }
}

/// <summary>
/// Dialog fake: records what was shown and answers <see cref="ConfirmAsync"/> with
/// <see cref="ConfirmResult"/> so the destructive database actions can be tested both ways.
/// </summary>
internal sealed class FakeDialogService : AgredoApplication.MVVM.Services.Abstractions.UI.IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public List<(string Title, string Message)> Alerts { get; } = new();

    public List<(string Title, string Message, string Accept, string Cancel)> Confirms { get; } = new();

    public List<string> Toasts { get; } = new();

    public Task AlertAsync(string title, string message, string cancel)
    {
        Alerts.Add((title, message));
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        Confirms.Add((title, message, accept, cancel));
        return Task.FromResult(ConfirmResult);
    }

    public Task<string?> ShowActionSheetAsync(string title, string cancel, params string[] options) =>
        Task.FromResult<string?>(null);

    public Task ToastAsync(string message)
    {
        Toasts.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Database maintenance fake: performs nothing and reports the state a test seeds, so the settings
/// page can be tested without touching real files.
/// </summary>
internal sealed class FakeDatabaseMaintenance : IDatabaseMaintenance
{
    public string DatabasePath { get; set; } = "test://unitracks.db";

    public string DatabaseFileName { get; set; } = "unitracks.db";

    public long DatabaseSizeBytes { get; set; } = 2 * 1024 * 1024;

    public bool HasPendingOperation { get; set; }

    public bool ConvertsLiteBackups { get; set; }

    public string PendingOperationText { get; set; } = string.Empty;

    public DateTimeOffset? LastImport { get; set; }

    public Task<string?> CreateExportCopyAsync() => Task.FromResult<string?>(ExportCopyPath);

    /// <summary>Path handed to the share sheet; null mimics "no database yet".</summary>
    public string? ExportCopyPath { get; set; } = "test://unitracks-export.db";

    public string? StageImportError { get; set; }

    public List<string> StagedImports { get; } = new();

    public int StagedResets { get; private set; }

    public Task<string?> StageImportAsync(string? sourceFilePath)
    {
        StagedImports.Add(sourceFilePath ?? string.Empty);
        return Task.FromResult(StageImportError);
    }

    public Task<string?> StageResetAsync()
    {
        StagedResets++;
        return Task.FromResult<string?>(null);
    }

    public DatabaseOperationResult ApplyPending() => new(false, null);
}

/// <summary>
/// Fingerprint store that keeps everything in memory. The ViewModel layer only needs
/// <see cref="RemoveAsync"/> (a deleted trip must not leave a fingerprint behind), so the read side
/// just returns what was seeded.
/// </summary>
internal sealed class FakeTripFingerprintService : UniTracks.Services.Comparison.ITripFingerprintService
{
    public List<UniTracks.Models.Comparison.TripFingerprint> Stored { get; } = new();

    /// <summary>Trip ids passed to <see cref="RemoveAsync"/>, in call order.</summary>
    public List<Guid> Removed { get; } = new();

    public Task<IReadOnlyList<UniTracks.Models.Comparison.TripFingerprint>> GetAllAsync()
        => Task.FromResult<IReadOnlyList<UniTracks.Models.Comparison.TripFingerprint>>(Stored);

    public Task<UniTracks.Models.Comparison.TripFingerprint?> GetAsync(Guid tripId)
        => Task.FromResult(Stored.FirstOrDefault(fingerprint => fingerprint.TripID == tripId));

    public Task<UniTracks.Models.Comparison.TripFingerprint?> EnsureAsync(UniTracks.Models.Trip.Trip trip)
        => Task.FromResult(Stored.FirstOrDefault(fingerprint => fingerprint.TripID == trip.ID));

    /// <summary>Trip ids passed to <see cref="RebuildAsync"/>, in call order.</summary>
    public List<Guid> Rebuilt { get; } = new();

    public Task<UniTracks.Models.Comparison.TripFingerprint?> RebuildAsync(UniTracks.Models.Trip.Trip trip)
    {
        Rebuilt.Add(trip.ID);
        return Task.FromResult(Stored.FirstOrDefault(fingerprint => fingerprint.TripID == trip.ID));
    }

    public Task<int> BackfillAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

    public Task RemoveAsync(Guid tripId)
    {
        Removed.Add(tripId);
        Stored.RemoveAll(fingerprint => fingerprint.TripID == tripId);
        return Task.CompletedTask;
    }
}
