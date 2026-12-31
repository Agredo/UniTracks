using System.Collections.ObjectModel;
using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.IO;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniTracks.Data.Repository;
using UniTracks.Models.Trip;
using UniTracks.Services.Comparison;
using UniTracks.Services.Data;
using UniTracks.Services.Dispatching;
using UniTracks.Services.Location;
using UniTracks.Services.Settings;
using UniTracks.Services.Sync;
using UniTracks.ViewModels.Controls.Popups;
using UniTracks.ViewModels.Guidance;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.ViewModels.Pages.Tabs;

public partial class TripTabPageViewModel : ObservableObject
{
    /// <summary>
    /// Trips the list shows at once. Reaching the end of the visible block appends the next one, so a
    /// card only has to be built for what is actually on screen.
    /// </summary>
    public const int PageSize = 15;

    public INavigationService Navigation { get; }
    public IPopupNavigationService PopupNavigation { get; }
    public ILocationService LocationService { get; }
    public IFileSystem FileSystem { get; }
    public IGpsDataStorageService GpsDataStorageService { get; }
    public IRepository Repository { get; }
    public ITripCardLayoutSettings TripCardLayoutSettings { get; }

    /// <summary>Remembers the filter, so the list opens the way the user left it.</summary>
    public ITripFilterSettings TripFilterSettings { get; }

    public string DatabasePath { get; }

    private readonly ITripFingerprintService fingerprints;
    private readonly IDeletedTrips deletedTrips;
    private readonly ITutorialEngine tutorial;

    /// <summary>The state of the store the list was read from, see <see cref="RefreshIfChangedAsync"/>.</summary>
    private long shownVersion = -1;

    /// <summary>
    /// Every trip, newest first. <see cref="filteredTrips"/> is this list after the filter, and
    /// <see cref="Trips"/> holds the leading block of that — so paging and filtering both work off
    /// the sort order of one list.
    /// </summary>
    private readonly List<Trip> allTrips = new List<Trip>();

    /// <summary>
    /// <see cref="allTrips"/> narrowed down by <see cref="Filters"/>. Paging iterates this list, not
    /// <see cref="allTrips"/>: otherwise scrolled-in trips that the filter excluded would appear.
    /// </summary>
    private readonly List<Trip> filteredTrips = new List<Trip>();

    /// <summary>The filter currently applied to the list.</summary>
    public TripFilters Filters { get; private set; } = TripFilters.Empty;

    /// <summary>The only collection bound to the list; holds a block of <see cref="filteredTrips"/>.</summary>
    [ObservableProperty]
    private ObservableCollection<Trip> trips = new ObservableCollection<Trip>();

    /// <summary>True while further trips are waiting behind <see cref="LoadMoreTripsCommand"/>.</summary>
    [ObservableProperty]
    private bool hasMoreTrips;

    /// <summary>
    /// How many filter groups are in use — the badge on the filter button. Tracks the groups, not the
    /// matching trips, so it stays meaningful when a filter simply matches everything.
    /// </summary>
    [ObservableProperty]
    private int activeFilterCount;

    /// <summary>True when at least one group narrows the list; styles the button and the empty text.</summary>
    [ObservableProperty]
    private bool hasActiveFilters;

    [ObservableProperty]
    private bool isCompactLayout;

    [ObservableProperty]
    private string? debugText;

    private Trip? selectedTrip;
    public Trip? SelectedTrip
    {
        get => selectedTrip;
        set
        {
            if (SetProperty(ref selectedTrip, value) && value is not null)
            {
                _ = Navigation.ShellNavigationTo("TripOverviewPage", new Dictionary<string, object> { { "parameter", value } });
            }
        }
    }

    [ObservableProperty]
    private bool refreshIndicatorVisible;

    /// <summary>
    /// True until the first read of the library has finished. The list is filled from one read, and
    /// until it arrives the empty view would claim there are no trips at all - so the page shows a
    /// spinner instead and only then decides between list and empty view.
    /// </summary>
    [ObservableProperty]
    private bool isLoading = true;

    public TripTabPageViewModel(
        INavigationService navigation,
        IPopupNavigationService popupNavigation,
        ILocationService locationService,
        IFileSystem fileSystem,
        IGpsDataStorageService gpsDataStorageService,
        IRepository repository,
        ITripFingerprintService fingerprints,
        ITripCardLayoutSettings tripCardLayoutSettings,
        ITripFilterSettings tripFilterSettings,
        IDeletedTrips deletedTrips,
        ITutorialEngine tutorial,
        IMainThread? mainThread = null,
        TripDistanceRecalculator? distanceRecalculator = null)
    {
        Navigation = navigation;
        PopupNavigation = popupNavigation;
        LocationService = locationService;
        FileSystem = fileSystem;
        GpsDataStorageService = gpsDataStorageService;
        Repository = repository;
        this.fingerprints = fingerprints;
        this.deletedTrips = deletedTrips;
        this.tutorial = tutorial;
        TripCardLayoutSettings = tripCardLayoutSettings;
        TripFilterSettings = tripFilterSettings;
        DatabasePath = repository.DatabasePath;
        IsCompactLayout = tripCardLayoutSettings.IsCompact;

        if (distanceRecalculator is not null)
        {
            var weakSelf = new WeakReference<TripTabPageViewModel>(this);
            distanceRecalculator.Changed += (_, _) =>
            {
                if (!weakSelf.TryGetTarget(out var viewModel))
                {
                    return;
                }

                if (mainThread is not null)
                {
                    mainThread.BeginInvokeOnMainThread(() => _ = viewModel.GetTrips());
                }
                else
                {
                    _ = viewModel.GetTrips();
                }
            };
        }

        // Restore before the first read, so the list never flashes the unfiltered trips.
        Filters = TripFilterStorage.Read(tripFilterSettings);
        ActiveFilterCount = Filters.ActiveCount;
        HasActiveFilters = Filters.HasAny;

        _ = GetTrips();
    }

    /// <summary>Re-reads the card layout preference (called from the page's OnAppearing).</summary>
    public void RefreshLayoutSettings()
    {
        IsCompactLayout = TripCardLayoutSettings.IsCompact;
    }

    /// <summary>
    /// Picks up trips that were recorded or received while another page was open. Leaves the list alone when it
    /// is still right, so that it keeps its scroll position.
    /// </summary>
    public async Task RefreshIfChangedAsync()
    {
        // The trip that is being recorded changes with every GPS point and is not finished yet.
        if (IsLoading || GpsDataStorageService.IsTripInProgress || shownVersion == Repository.DataVersion)
        {
            return;
        }

        var version = Repository.DataVersion;
        var stored = (await Repository.GetAllAsync<Trip>()).Select(trip => trip.ID).ToHashSet();
        if (stored.SetEquals(allTrips.Select(trip => trip.ID)))
        {
            shownVersion = version;
            return;
        }

        await GetTrips();
    }

    private async Task GetTrips()
    {
        try
        {
            await ReadTrips();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ReadTrips()
    {
        // Read without the GPS points on purpose: a trip carries one point per second of recording,
        // so pulling them in for every trip made this the most expensive read in the app - while the
        // cards only need the trip's own values and its type. The overview reads the points of the
        // one trip it opens.
        shownVersion = Repository.DataVersion;
        var orderedTrips = (await Repository.GetAllAsync<Trip>(
                trip => trip.TripType!,
                trip => trip.Weather!,
                trip => trip.HeartRates!))
            .OrderByDescending(trip => trip.StartTime)
            .ToList();

        allTrips.Clear();
        allTrips.AddRange(orderedTrips);

        ApplyFilters(Filters, persist: false);
    }

    /// <summary>
    /// Narrows <see cref="allTrips"/> with <see cref="Filters"/> and repages from the result. Also the
    /// place where a changed filter is written back, so every entry point (sheet, reset, restore)
    /// behaves the same.
    /// </summary>
    public void ApplyFilters(TripFilters filters, bool persist = true)
    {
        Filters = filters;
        ActiveFilterCount = filters.ActiveCount;
        HasActiveFilters = filters.HasAny;

        if (persist)
        {
            TripFilterStorage.Write(TripFilterSettings, filters);
        }

        filteredTrips.Clear();
        filteredTrips.AddRange(allTrips.Where(filters.Matches));

        RefreshIndicatorVisible = false;

        // Assigning the collection in one go raises a single change notification instead of one
        // per trip, which keeps the list from re-measuring itself for every single item.
        Trips = new ObservableCollection<Trip>(filteredTrips.Take(PageSize));
        HasMoreTrips = filteredTrips.Count > Trips.Count;
    }

    /// <summary>Opens the filter sheet and applies whatever the user picked.</summary>
    [RelayCommand]
    private async Task OpenFilters()
    {
        tutorial.Report(GuidanceEvents.FilterUsed);

        // The sheet counts against the full list, so the counter reflects what a filter would leave
        // behind rather than what happens to be scrolled into view.
        var result = await PopupNavigation.ShowPopupAsync<TripFilterPopupViewModel, TripFilters?>(
            viewModel => viewModel.InitializeAsync(allTrips, Filters));

        if (result is not null)
        {
            ApplyFilters(result);
        }
    }

    [RelayCommand]
    private void ResetFilters() => ApplyFilters(TripFilters.Empty);

    /// <summary>
    /// Appends the next block of trips. The list calls this when the user scrolls close to the end
    /// (and from its footer, which covers a screen tall enough to show the whole first block).
    /// </summary>
    [RelayCommand]
    private void LoadMoreTrips()
    {
        if (!HasMoreTrips)
        {
            return;
        }

        foreach (var trip in filteredTrips.Skip(Trips.Count).Take(PageSize))
        {
            Trips.Add(trip);
        }

        HasMoreTrips = filteredTrips.Count > Trips.Count;
    }

    [RelayCommand]
    private void SelectedTripChanged()
    {
        // Selection is handled via the SelectedTrip property setter.
    }

    [RelayCommand]
    private async Task Refresh()
    {
        await GetTrips();
        RefreshIndicatorVisible = false;
    }

    public async Task RenameTripAsync(Trip trip, string newName)
    {
        tutorial.Report(GuidanceEvents.TripManaged);
        trip.Name = newName;
        await Repository.Update(trip);
        await GetTrips();
    }

    public async Task DeleteTripAsync(Trip trip)
    {
        // A trip owns its GPS points, but the store has no cascade delete for them (the foreign key
        // is only set to NULL), so remove the points explicitly — otherwise every deleted trip left
        // its locations behind and the database grew without bound.
        var locations = (await Repository.GetAsync<LocationModel>(location => location.TripID == trip.ID)).ToList();
        if (locations.Count > 0)
        {
            await Repository.DeleteRange(locations);
        }

        await Repository.Delete(trip);

        // The fingerprint is a derived summary of the trip, so it goes with it. Leaving it behind
        // would keep a deleted trip listed in every other trip's comparison.
        await fingerprints.RemoveAsync(trip.ID);

        // Otherwise the next sync with another device would bring it back.
        await deletedTrips.AddAsync(trip.ID);
        tutorial.Report(GuidanceEvents.TripManaged);

        await GetTrips();
    }
}
